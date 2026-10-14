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
    /// <summary>
    /// Purchases → entitlements → pack installs. Entitlements are applied only from <see cref="IPurchases.Granted"/>
    /// (verified and confirmed by the store), so a consumable is credited exactly once; restores re-apply
    /// non-consumables idempotently.
    /// </summary>
    public sealed class Shop
    {
        private readonly GameContext _ctx;

        public Shop(GameContext ctx, PackInstaller packs)
        {
            _ctx = ctx;
            Packs = packs;
            _ctx.Services.Purchases.Granted += OnGranted;
        }

        public PackInstaller Packs { get; }

        /// <summary>Raised after an entitlement has been saved (screens refresh).</summary>
        public event Action<string> Changed;

        public Task<IReadOnlyList<Services.Product>> Catalog() => _ctx.Services.Purchases.Catalog();

        public async Task<PurchaseResult> Buy(string productId)
        {
            _ctx.Services.Analytics.Event("purchase_started", new Dictionary<string, object> { ["productId"] = productId });
            var r = await _ctx.Services.Purchases.Buy(productId);
            if (!r.Success)
                _ctx.Services.Analytics.Event("purchase_failed", new Dictionary<string, object> { ["productId"] = productId, ["error"] = r.Error ?? "" });
            return r;
        }

        /// <summary>Restore purchases: re-applies every owned non-consumable. Returns how many were restored.</summary>
        public async Task<int> Restore()
        {
            var owned = await _ctx.Services.Purchases.Restore();
            var fresh = owned.Where(id => !Entitlements.Owns(_ctx.Save.Current, id)).ToArray();
            if (fresh.Length > 0) await _ctx.Save.Update(d => fresh.Aggregate(d, Entitlements.Apply));
            _ctx.Services.Analytics.Event("purchases_restored", new Dictionary<string, object> { ["count"] = fresh.Length });
            foreach (var id in fresh) Changed?.Invoke(id);
            await InstallOwnedPacks(CancellationToken.None);
            return fresh.Length;
        }

        /// <summary>Installs (or re-registers from the device cache) every owned pack. Called at boot and after a restore.</summary>
        public async Task InstallOwnedPacks(CancellationToken ct)
        {
            foreach (var pack in _ctx.Save.Current.OwnedPacks.ToArray())
                if (!Packs.IsInstalled(pack)) await Packs.Install(pack, ct);
        }

        private void OnGranted(string productId) => _ = Grant(productId);

        private async Awaitable Grant(string productId)
        {
            try
            {
                await _ctx.Save.Update(d => Entitlements.Apply(d, productId));
                _ctx.Services.Analytics.Event("purchase", new Dictionary<string, object> { ["productId"] = productId });
                Changed?.Invoke(productId);
                var p = StoreCatalog.Find(productId);
                if (p != null && p.Kind == ProductKind.Pack) await Packs.Install(p.Grant, CancellationToken.None);
                Changed?.Invoke(productId);
            }
            catch (Exception e)
            {
                Debug.LogError($"[shop] granting {productId} failed: {e.Message}");
            }
        }
    }
}
