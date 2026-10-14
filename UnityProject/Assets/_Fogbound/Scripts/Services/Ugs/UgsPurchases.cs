#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;
using CoreCatalog = Fogbound.Core.StoreCatalog;

namespace Fogbound.Services
{
    /// <summary>
    /// Unity IAP 5 (App Store / Google Play). Products come from <see cref="CoreCatalog"/>; prices from the store.
    /// A pending order is confirmed only after the proxy verifies its receipt — an unverified order stays pending and the
    /// store re-delivers it next launch, so nothing is lost and nothing is granted without a check.
    /// </summary>
    public sealed class UgsPurchases : IPurchases
    {
        private readonly IReceiptVerifier _verifier;
        private readonly string _storeName;
        private readonly HashSet<string> _owned = new HashSet<string>();
        private readonly Dictionary<string, TaskCompletionSource<PurchaseResult>> _waiting = new Dictionary<string, TaskCompletionSource<PurchaseResult>>();
        private StoreController? _store;
        private Task? _connecting;
        private List<UnityEngine.Purchasing.Product> _products = new List<UnityEngine.Purchasing.Product>();

        public UgsPurchases(IReceiptVerifier verifier)
        {
            _verifier = verifier;
            _storeName = Application.platform == RuntimePlatform.IPhonePlayer ? "apple" : "google";
        }

        public async Task<IReadOnlyList<Fogbound.Services.Product>> Catalog()
        {
            await Connect();
            return _products
                .Where(p => CoreCatalog.Find(p.definition.id) != null)
                .Select(p => new Fogbound.Services.Product(p.definition.id, "ui.shop." + p.definition.id, p.metadata.localizedPriceString, p.definition.type == ProductType.Consumable))
                .ToArray();
        }

        public async Task<PurchaseResult> Buy(string id)
        {
            await Connect();
            var product = _store!.GetProductById(id);
            if (product == null || !product.availableToPurchase) return new PurchaseResult(false, id, "unavailable");
            var tcs = new TaskCompletionSource<PurchaseResult>();
            _waiting[id] = tcs;
            _store.PurchaseProduct(product);
            return await tcs.Task;
        }

        public event Action<string>? Granted;

        public Task<IReadOnlyList<string>> Owned() => Task.FromResult<IReadOnlyList<string>>(_owned.ToArray());

        public async Task<IReadOnlyList<string>> Restore()
        {
            await Connect();
            var done = new TaskCompletionSource<bool>();
            _store!.RestoreTransactions((ok, _) => done.TrySetResult(ok));
            await Task.WhenAny(done.Task, Task.Delay(15000));
            _store.FetchPurchases();
            await Task.Delay(500);
            return _owned.ToArray();
        }

        private Task Connect() => _connecting ??= ConnectOnce();

        private async Task ConnectOnce()
        {
            _store = UnityIAPServices.StoreController();
            _store.OnPurchasePending += order => _ = OnPending(order);
            _store.OnPurchaseConfirmed += order => Complete(order, true, null);
            _store.OnPurchaseFailed += order => Complete(order, false, order.FailureReason.ToString());
            _store.OnPurchasesFetched += orders =>
            {
                foreach (var o in orders.ConfirmedOrders) foreach (var item in o.CartOrdered.Items()) Own(item.Product.definition.id);
                foreach (var o in orders.PendingOrders) _ = OnPending(o);
            };
            var fetched = new TaskCompletionSource<bool>();
            _store.OnProductsFetched += list =>
            {
                _products = list;
                fetched.TrySetResult(true);
            };
            _store.OnProductsFetchFailed += failure =>
            {
                Debug.LogWarning($"[iap] product fetch failed: {failure.FailureReason}");
                fetched.TrySetResult(false);
            };
            await _store.Connect();
            _store.FetchProducts(CoreCatalog.Products
                .Select(p => new ProductDefinition(p.Id, p.Consumable ? ProductType.Consumable : ProductType.NonConsumable)).ToList());
            await Task.WhenAny(fetched.Task, Task.Delay(15000));
            _store.FetchPurchases();
        }

        private async Task OnPending(PendingOrder order)
        {
            var id = order.CartOrdered.Items().FirstOrDefault()?.Product.definition.id ?? "";
            try
            {
                var ok = await _verifier.Verify(_storeName, id, order.Info.Receipt, order.Info.TransactionID, CancellationToken.None);
                if (ok) _store!.ConfirmPurchase(order);
                else Resolve(id, new PurchaseResult(false, id, "verification_pending"));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[iap] verification failed for {id}: {e.Message}");
                Resolve(id, new PurchaseResult(false, id, "verification_pending"));
            }
        }

        private void Complete(Order order, bool success, string? error)
        {
            foreach (var item in order.CartOrdered.Items())
            {
                var id = item.Product.definition.id;
                if (success)
                {
                    Own(id);
                    Granted?.Invoke(id);
                }
                Resolve(id, new PurchaseResult(success, id, error));
            }
        }

        private void Own(string id)
        {
            var p = CoreCatalog.Find(id);
            if (p != null && !p.Consumable) _owned.Add(id);
        }

        private void Resolve(string id, PurchaseResult result)
        {
            if (_waiting.TryGetValue(id, out var tcs))
            {
                _waiting.Remove(id);
                tcs.TrySetResult(result);
            }
        }
    }
}
