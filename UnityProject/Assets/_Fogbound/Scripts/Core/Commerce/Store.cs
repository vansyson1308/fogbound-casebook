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
    public sealed record StoreProduct(string Id, ProductKind Kind, bool Consumable, string Grant = "", int Amount = 0, bool Seasonal = false);

    public static class StoreCatalog
    {
        public const string Pack1 = "pack1";
        public const string Xmas = "xmas";

        public static readonly IReadOnlyList<StoreProduct> Products = new[]
        {
            new StoreProduct("pack1_lamplighter", ProductKind.Pack, false, Pack1),
            new StoreProduct("seasonal_xmas", ProductKind.Pack, false, Xmas, Seasonal: true),
            new StoreProduct("hints_10", ProductKind.Hints, true, Amount: 10),
            new StoreProduct("decor_gaslight", ProductKind.Decor, false, "gaslight"),
            new StoreProduct("outfit_scarf", ProductKind.Outfit, false, "scarf"),
            new StoreProduct("outfit_bowtie", ProductKind.Outfit, false, "bowtie"),
        };

        public static StoreProduct? Find(string id) => Products.FirstOrDefault(p => p.Id == id);

        /// <summary>
        /// Whether a product may be offered now: seasonal products only during their sale (or when owned); a pack still
        /// on stand-in art (<paramref name="artPending"/>) is never sold, though owners keep it.
        /// </summary>
        public static bool Listed(StoreProduct p, string? seasonalSale, bool owned, bool artPending = false)
        {
            if (owned) return true;
            if (artPending) return false;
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

        public static HintAccess Check(bool daily, int hintsUsedThisCase, int hintsOwned)
        {
            if (daily || hintsUsedThisCase < FreePerCase) return HintAccess.Free;
            return hintsOwned > 0 ? HintAccess.UsesOwned : HintAccess.NeedsPurchase;
        }
    }
}
