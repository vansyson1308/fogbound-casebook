using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using Fogbound.Services;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>One line of the shop. <c>Price</c> is the store's own text; empty when the store gave none (owned lines only).</summary>
    public sealed record ShopItem(StoreProduct Product, string Price, bool Owned, bool Ready);

    /// <summary>
    /// Between the screens and <see cref="IPurchases"/>: what may be offered, pack installs and analytics. Rights are
    /// written by the purchase coordinator (after the server verified them and before the store order is finished);
    /// nothing here can grant one.
    /// </summary>
    public sealed class Shop : IDisposable
    {
        private readonly GameContext _ctx;

        public Shop(GameContext ctx, PackInstaller packs)
        {
            _ctx = ctx;
            Packs = packs;
            _ctx.Services.Purchases.Granted += OnGranted;
            _ctx.Services.Purchases.Revoked += OnRevoked;
        }

        /// <summary>The purchases outlive this game context (a restart after "Delete my data"); this object must not.</summary>
        public void Dispose()
        {
            _ctx.Services.Purchases.Granted -= OnGranted;
            _ctx.Services.Purchases.Revoked -= OnRevoked;
        }

        public PackInstaller Packs { get; }

        /// <summary>Raised when an entitlement or the state of its pack has changed (screens refresh).</summary>
        public event Action<string> Changed;

        /// <summary>There is a shop to open: this build has a store. Owners can still restore while sales are closed.</summary>
        public bool Exists => _ctx.Services.Purchases.Configured;

        /// <summary>New sales are possible here. The remote switch can only close the till, never open one.</summary>
        public bool Selling => Exists && _ctx.Services.Config.Get(RemoteKeys.StoreSale, RemoteKeys.StoreSaleDefault);

        /// <summary>The pack may be shown to somebody who does not own it.</summary>
        public bool Offers(string pack) => Selling && StoreCatalog.ForPack(pack) is { } p && Listed(p, owned: false);

        private bool Listed(StoreProduct p, bool owned) => StoreCatalog.Listed(p,
            _ctx.Services.Config.Get(RemoteKeys.SeasonalSale, RemoteKeys.SeasonalSaleDefault), owned, p.Kind == ProductKind.Pack && _ctx.ArtPending(p.Grant));

        public Task<CatalogResult> Catalog(CancellationToken ct) => _ctx.Services.Purchases.Catalog(ct);

        /// <summary>Owned products always; others only with a price from the store and while sales are open.</summary>
        public IReadOnlyList<ShopItem> Items(CatalogResult catalog)
        {
            var items = new List<ShopItem>();
            foreach (var p in StoreCatalog.Products)
            {
                var owned = Entitlements.Owns(_ctx.Save.Current, p.Id);
                var price = catalog?.Products.FirstOrDefault(l => l.ProductId == p.Id)?.PriceText ?? "";
                if (!Listed(p, owned) || (!owned && (!Selling || price.Length == 0))) continue;
                items.Add(new ShopItem(p, price, owned, p.Kind != ProductKind.Pack || Packs.IsInstalled(p.Grant)));
            }
            return items;
        }

        public async Task<BuyResult> Buy(string productId, CancellationToken ct)
        {
            if (!Selling) return new BuyResult(BuyStatus.Unavailable, productId, "sale_closed");
            Event("purchase_started", productId);
            var r = await _ctx.Services.Purchases.Buy(productId, ct);
            if (!r.Success) Event("purchase_not_completed", productId, ("status", r.Status.ToString().ToLowerInvariant()), ("reason", r.Reason));
            return r;
        }

        public async Task<RestoreResult> Restore(CancellationToken ct)
        {
            var r = await _ctx.Services.Purchases.Restore(ct);
            _ctx.Services.Analytics.Event("purchases_restored", new Dictionary<string, object>
            {
                ["status"] = r.Status.ToString().ToLowerInvariant(), ["count"] = r.Restored.Count,
            });
            await InstallOwnedPacks();
            return r;
        }

        /// <summary>Finishes interrupted purchases and picks up refunds. Quiet: problems wait for the next try.</summary>
        public async Task Reconcile(CancellationToken ct)
        {
            try
            {
                await _ctx.Services.Purchases.Reconcile(ct);
            }
            catch (Exception e)
            {
                if (!(e is OperationCanceledException)) Debug.LogWarning($"[shop] reconcile: {e.Message}");
            }
        }

        /// <summary>Installs (or re-registers from the device) every owned pack. Called at boot and after a restore.</summary>
        public async Task InstallOwnedPacks()
        {
            foreach (var pack in _ctx.Save.Current.OwnedPacks.ToArray()) await InstallPack(pack);
        }

        public async Task<bool> InstallPack(string pack)
        {
            if (Packs.IsInstalled(pack)) return true;
            var ok = await Packs.Install(pack);
            _ctx.Services.Analytics.Event(ok ? "pack_ready" : "pack_failed", new Dictionary<string, object> { ["pack"] = pack });
            // Not after a failure: a rebuilt list would wipe the message the asking screen is about to show.
            if (ok && StoreCatalog.ForPack(pack) is { } p) Changed?.Invoke(p.Id);
            return ok;
        }

        private void OnGranted(GrantInfo grant) => _ = Deliver(grant);

        private async Awaitable Deliver(GrantInfo grant)
        {
            try
            {
                if (grant.IsNew && grant.Source == GrantSource.Purchase) Event("purchase", grant.ProductId, ("environment", grant.Environment));
                // The store repeats what is already owned at every start and resume: nothing has changed then.
                if (grant.IsNew) Changed?.Invoke(grant.ProductId);
                if (StoreCatalog.Find(grant.ProductId) is { Kind: ProductKind.Pack } p) await InstallPack(p.Grant);
            }
            catch (Exception e)
            {
                Debug.LogError($"[shop] delivering {grant.ProductId} failed: {e.Message}");
            }
        }

        private void OnRevoked(string productId)
        {
            Event("purchase_revoked", productId);
            Changed?.Invoke(productId);
        }

        private void Event(string name, string productId, params (string key, string value)[] extra)
        {
            var props = new Dictionary<string, object> { ["productId"] = productId };
            foreach (var (key, value) in extra) props[key] = value;
            _ctx.Services.Analytics.Event(name, props);
        }
    }
}
