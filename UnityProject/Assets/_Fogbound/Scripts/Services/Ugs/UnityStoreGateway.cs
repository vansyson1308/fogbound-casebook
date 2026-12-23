// Only with com.unity.purchasing in Packages/manifest.json (docs/release/SELLING_PACK1.md).
#if FOGBOUND_IAP
#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Fogbound.Services
{
    /// <summary>
    /// The App Store / Google Play through Unity IAP 5: a translation layer with no decisions of its own (those are in
    /// <see cref="PurchaseCoordinator"/>, where they are tested). It is the only code that finalizes an order. Every call
    /// ends within its time limit; a late answer from the store still arrives through <see cref="OrderPaid"/>.
    /// </summary>
    public sealed class UnityStoreGateway : IStoreGateway
    {
        private static readonly TimeSpan ConnectLimit = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan FetchLimit = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan ConfirmLimit = TimeSpan.FromSeconds(30);
        // The App Store may ask for the password first.
        private static readonly TimeSpan SyncLimit = TimeSpan.FromMinutes(2);

        private readonly Dictionary<string, TaskCompletionSource<StoreCall>> _confirming = new Dictionary<string, TaskCompletionSource<StoreCall>>();
        private StoreController? _store;
        // The store's own word: Connect() of IAP 5 ends normally even when it failed, and a connection can be lost later.
        private bool Connected => _store != null && _store.GetConnectionState() == ConnectionState.Connected;
        private TaskCompletionSource<ProductsFetch>? _products;
        private TaskCompletionSource<OrdersFetch>? _orders;

        public string Store => Application.platform == RuntimePlatform.IPhonePlayer ? "apple" : "google";

        public event Action<StoreOrder>? OrderPaid;
        public event Action<string>? OrderDeferred;
        public event Action<StoreFailure>? PurchaseFailed;

        public async Task<StoreCall> Connect(CancellationToken ct)
        {
            if (Connected) return StoreCall.Success;
            if (_store == null)
            {
                _store = UnityIAPServices.StoreController();
                Listen(_store);
            }
            try
            {
                var connect = _store.Connect();
                if (!await EndsWithin(connect, ConnectLimit, ct)) return new StoreCall(StoreCallStatus.TimedOut, "connect");
                await connect;
                return Connected ? StoreCall.Success : new StoreCall(StoreCallStatus.Unavailable, "not_connected");
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                return new StoreCall(StoreCallStatus.Unavailable, e.Message);
            }
        }

        private void Listen(StoreController store)
        {
            store.OnStoreConnected += () => Debug.Log("[iap] store connected");
            store.OnStoreDisconnected += why => Debug.LogWarning($"[iap] store disconnected: {why.message}");
            store.OnProductsFetched += list => _products?.TrySetResult(new ProductsFetch(StoreCallStatus.Ok,
                list.Where(p => p.availableToPurchase && p.metadata != null)
                    .Select(p => new StoreListing(p.definition.id, p.metadata.localizedPriceString ?? "", p.definition.type == ProductType.Consumable)).ToArray()));
            store.OnProductsFetchFailed += why => _products?.TrySetResult(
                new ProductsFetch(StoreCallStatus.Unavailable, Array.Empty<StoreListing>(), why.FailureReason));
            store.OnPurchasesFetched += orders => _orders?.TrySetResult(new OrdersFetch(StoreCallStatus.Ok,
                orders.ConfirmedOrders.Select(ToOrder).ToArray(), orders.PendingOrders.Select(ToOrder).ToArray()));
            store.OnPurchasesFetchFailed += why => _orders?.TrySetResult(OrdersFetch.Failed(StoreCallStatus.Unavailable, why.message));
            store.OnPurchasePending += order => OrderPaid?.Invoke(ToOrder(order));
            store.OnPurchaseDeferred += order => OrderDeferred?.Invoke(ProductOf(order));
            store.OnPurchaseConfirmed += order =>
            {
                // The same event carries success and failure: only a ConfirmedOrder is a finished one.
                var call = order is ConfirmedOrder ? StoreCall.Success
                    : new StoreCall(StoreCallStatus.Unavailable, order is FailedOrder f ? f.Details : "not_confirmed");
                if (_confirming.TryGetValue(KeyOf(order), out var waiting)) waiting.TrySetResult(call);
            };
            store.OnPurchaseFailed += order => PurchaseFailed?.Invoke(new StoreFailure(ProductOf(order), Kind(order.FailureReason), order.FailureReason.ToString()));
        }

        public async Task<ProductsFetch> FetchProducts(IReadOnlyList<StoreProduct> products, CancellationToken ct)
        {
            if (_store == null || !Connected) return new ProductsFetch(StoreCallStatus.Unavailable, Array.Empty<StoreListing>(), "not_connected");
            var answer = _products = new TaskCompletionSource<ProductsFetch>();
            _store.FetchProducts(products.Select(p => new ProductDefinition(p.Id, p.Consumable ? ProductType.Consumable : ProductType.NonConsumable)).ToList());
            return await EndsWithin(answer.Task, FetchLimit, ct)
                ? await answer.Task
                : new ProductsFetch(StoreCallStatus.TimedOut, Array.Empty<StoreListing>(), "products");
        }

        public async Task<OrdersFetch> FetchOrders(CancellationToken ct)
        {
            if (_store == null || !Connected) return OrdersFetch.Failed(StoreCallStatus.Unavailable, "not_connected");
            var answer = _orders = new TaskCompletionSource<OrdersFetch>();
            _store.FetchPurchases();
            return await EndsWithin(answer.Task, FetchLimit, ct) ? await answer.Task : OrdersFetch.Failed(StoreCallStatus.TimedOut, "purchases");
        }

        public async Task<StoreCall> SyncAccount(CancellationToken ct)
        {
            if (_store == null || !Connected) return new StoreCall(StoreCallStatus.Unavailable, "not_connected");
            var done = new TaskCompletionSource<StoreCall>();
            _store.RestoreTransactions((ok, error) => done.TrySetResult(ok ? StoreCall.Success : new StoreCall(StoreCallStatus.Unavailable, error ?? "")));
            return await EndsWithin(done.Task, SyncLimit, ct) ? await done.Task : new StoreCall(StoreCallStatus.TimedOut, "sync");
        }

        public void StartPurchase(string productId)
        {
            var product = Connected ? _store!.GetProductById(productId) : null;
            if (product == null) PurchaseFailed?.Invoke(new StoreFailure(productId, StoreFailureKind.Unavailable, "no_product"));
            else _store!.PurchaseProduct(product);
        }

        public async Task<StoreCall> Finalize(StoreOrder order, CancellationToken ct)
        {
            // A confirmed order has nothing left to finish.
            if (!(order.Handle is PendingOrder pending)) return StoreCall.Success;
            if (_store == null) return new StoreCall(StoreCallStatus.Unavailable, "not_connected");
            var key = KeyOf(pending);
            var answer = _confirming[key] = new TaskCompletionSource<StoreCall>();
            try
            {
                _store.ConfirmPurchase(pending);
                return await EndsWithin(answer.Task, ConfirmLimit, ct) ? await answer.Task : new StoreCall(StoreCallStatus.TimedOut, "confirm");
            }
            finally
            {
                _confirming.Remove(key);
            }
        }

        private StoreOrder ToOrder(Order order)
        {
            var apple = Store == "apple";
            // Apple: the signed transaction is enough and the old-style receipt can be too large for the server.
            return new StoreOrder(ProductOf(order), order.Info.TransactionID ?? "", apple ? "" : order.Info.Receipt ?? "",
                apple ? order.Info.Apple?.jwsRepresentation : null, order);
        }

        private static string ProductOf(Order order) => order.CartOrdered.Items().FirstOrDefault()?.Product?.definition?.id ?? "";

        private static string KeyOf(Order order) => string.IsNullOrEmpty(order.Info?.TransactionID) ? ProductOf(order) : order.Info!.TransactionID;

        private static StoreFailureKind Kind(PurchaseFailureReason reason) => reason switch
        {
            PurchaseFailureReason.UserCancelled => StoreFailureKind.Cancelled,
            PurchaseFailureReason.DuplicateTransaction => StoreFailureKind.AlreadyOwned,
            PurchaseFailureReason.PurchasingUnavailable => StoreFailureKind.Unavailable,
            PurchaseFailureReason.ProductUnavailable => StoreFailureKind.Unavailable,
            _ => StoreFailureKind.Other,
        };

        private static async Task<bool> EndsWithin(Task work, TimeSpan limit, CancellationToken ct)
        {
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var first = await Task.WhenAny(work, Task.Delay(limit, stop.Token));
            stop.Cancel();
            ct.ThrowIfCancellationRequested();
            return first == work;
        }
    }
}
#endif
