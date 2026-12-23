#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    public enum ProductKind { Pack, Hints, Decor, Outfit }

    /// <summary>
    /// A store product and what it grants. Prices never live here: they come from the store catalog at runtime
    /// (Design Bible §6 — prices shown before purchase). Display name key: "ui.shop.&lt;id&gt;".
    /// </summary>
    /// <param name="Grant">Pack id, décor set id or outfit id the product unlocks.</param>
    /// <param name="Amount">Hints per purchase (consumables).</param>
    /// <param name="Seasonal">Time-limited: listed only while Remote Config <c>seasonal_sale</c> names its pack (owners always see it).</param>
    /// <param name="OnSale">Part of this release. A product that is not ready stays off sale in the binary: no remote flag can switch it on.</param>
    public sealed record StoreProduct(string Id, ProductKind Kind, bool Consumable, string Grant = "", int Amount = 0, bool Seasonal = false, bool OnSale = false);

    public static class StoreCatalog
    {
        public const string Pack1 = "pack1";
        public const string Xmas = "xmas";

        public static readonly IReadOnlyList<StoreProduct> Products = new[]
        {
            // DECISION: the first release is free and has no till at all (docs/release/SELLING_PACK1.md). When sales open,
            // this one product is on sale. The others keep their ids and grants, so an entitlement that already exists is
            // honoured, but they cannot be offered or bought.
            new StoreProduct("pack1_lamplighter", ProductKind.Pack, false, Pack1, OnSale: true),
            new StoreProduct("seasonal_xmas", ProductKind.Pack, false, Xmas, Seasonal: true),
            new StoreProduct("hints_10", ProductKind.Hints, true, Amount: 10),
            new StoreProduct("decor_gaslight", ProductKind.Decor, false, "gaslight"),
            new StoreProduct("outfit_scarf", ProductKind.Outfit, false, "scarf"),
            new StoreProduct("outfit_bowtie", ProductKind.Outfit, false, "bowtie"),
        };

        /// <summary>Whether the ten-hint bundle can be bought in this release.</summary>
        public static bool HintsOnSale => Products.Any(p => p.Kind == ProductKind.Hints && p.OnSale);

        public static StoreProduct? Find(string id) => Products.FirstOrDefault(p => p.Id == id);

        /// <summary>
        /// Whether a product may be offered now: seasonal products only during their sale (or when owned); a pack still
        /// on stand-in art (<paramref name="artPending"/>) is never sold, though owners keep it.
        /// </summary>
        public static bool Listed(StoreProduct p, string? seasonalSale, bool owned, bool artPending = false)
        {
            if (owned) return true;
            if (artPending || !p.OnSale) return false;
            return !p.Seasonal || (!string.IsNullOrEmpty(seasonalSale) && seasonalSale == p.Grant);
        }

        /// <summary>The product that unlocks a pack (null for free content).</summary>
        public static StoreProduct? ForPack(string packId) => Products.FirstOrDefault(p => p.Kind == ProductKind.Pack && p.Grant == packId);
    }

    /// <summary>Applies what a verified purchase (or a restore) grants. Idempotent for non-consumables.</summary>
    public static class Entitlements
    {
        public static SaveData Apply(SaveData save, string productId)
        {
            var p = StoreCatalog.Find(productId);
            if (p == null) return save;
            return p.Kind switch
            {
                ProductKind.Pack => save.OwnedPacks.Contains(p.Grant) ? save : save with { OwnedPacks = save.OwnedPacks.Append(p.Grant).ToArray() },
                ProductKind.Hints => save with { HintsOwned = save.HintsOwned + p.Amount },
                ProductKind.Decor => save with
                {
                    DecorOwned = save.DecorOwned.Concat(Study.Catalog.Where(i => i.Set == p.Grant).Select(i => i.Id)).Distinct().ToArray(),
                },
                ProductKind.Outfit => save.Outfits.Contains(p.Grant) ? save : save with { Outfits = save.Outfits.Append(p.Grant).ToArray() },
                _ => save,
            };
        }

        /// <summary>Records a verified right and what it unlocks.</summary>
        public static SaveData Grant(SaveData save, string productId, EntitlementRecord record)
        {
            var rights = save.Entitlements.ToDictionary(kv => kv.Key, kv => kv.Value);
            rights[productId] = record;
            return Apply(save, productId) with { Entitlements = rights };
        }

        /// <summary>Takes a refunded right back. Case progress, XP and everything else stay as they are.</summary>
        public static SaveData Revoke(SaveData save, string productId, string entitlementId)
        {
            if (!save.Entitlements.TryGetValue(productId, out var held) || held.EntitlementId != entitlementId) return save;
            var p = StoreCatalog.Find(productId);
            var rights = save.Entitlements.Where(kv => kv.Key != productId).ToDictionary(kv => kv.Key, kv => kv.Value);
            var next = save with { Entitlements = rights };
            return p?.Kind switch
            {
                ProductKind.Pack => next with { OwnedPacks = save.OwnedPacks.Where(x => x != p.Grant).ToArray() },
                ProductKind.Outfit => next with { Outfits = save.Outfits.Where(x => x != p.Grant).ToArray() },
                ProductKind.Decor => next with { DecorOwned = save.DecorOwned.Where(id => Study.Catalog.All(i => i.Id != id || i.Set != p.Grant)).ToArray() },
                _ => next,
            };
        }

        public static bool OwnsPack(SaveData save, string? packId) => string.IsNullOrEmpty(packId) || save.OwnedPacks.Contains(packId);

        /// <summary>Non-consumables the save already holds (restore skips re-granting them).</summary>
        public static bool Owns(SaveData save, string productId)
        {
            var p = StoreCatalog.Find(productId);
            if (p == null || p.Consumable) return false;
            return p.Kind switch
            {
                ProductKind.Pack => save.OwnedPacks.Contains(p.Grant),
                ProductKind.Decor => Study.Catalog.Where(i => i.Set == p.Grant).All(i => save.DecorOwned.Contains(i.Id)),
                ProductKind.Outfit => save.Outfits.Contains(p.Grant),
                _ => false,
            };
        }
    }

    public enum HintAccess { Free, UsesOwned, NeedsPurchase }

    /// <summary>
    /// Design Bible §6: 3 free hints per story case, then one owned hint each (bought 10 at a time). The Morning Edition
    /// never sells hints: its hints are free and only mark the result as assisted.
    /// </summary>
    public static class HintPolicy
    {
        public const int FreePerCase = 3;

        /// <param name="bundleOnSale">While no hint bundle is sold, every hint is free: nobody meets a paywall that has no till.</param>
        public static HintAccess Check(bool daily, int hintsUsedThisCase, int hintsOwned, bool bundleOnSale)
        {
            if (daily || !bundleOnSale || hintsUsedThisCase < FreePerCase) return HintAccess.Free;
            return hintsOwned > 0 ? HintAccess.UsesOwned : HintAccess.NeedsPurchase;
        }
    }
}
