#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;

namespace Fogbound.Tests.Core
{
    /// <summary>What Apple or Google remembers for one store account. Outlives the app, a reinstall and the device.</summary>
    internal sealed class StoreAccount
    {
        public sealed class Tx
        {
            public string Id = "";
            public string ProductId = "";
            public bool Finalized;
            public bool Refunded;
            public bool Deferred;
            public int FinalizeCalls;
        }

        public readonly List<Tx> Transactions = new List<Tx>();
        public int Charges;
    }

    /// <summary>The receipt server: truth comes from the store account, rights are keyed by the store transaction.</summary>
    internal sealed class FakeServer : IEntitlementVerifier
    {
        private readonly List<StoreAccount> _accounts = new List<StoreAccount>();
        public Verification? Override;
        public int FailFirst;
        public int Calls;
        public bool Hang;
        public bool StatusDown;

        public FakeServer(params StoreAccount[] accounts) => _accounts.AddRange(accounts);
        public static string IdFor(string tx) => "ent-" + tx;

        public Task<Verification> Verify(string store, StoreOrder order, CancellationToken ct)
        {
            Calls++;
            if (Hang) return new TaskCompletionSource<Verification>().Task;
            if (FailFirst > 0)
            {
                FailFirst--;
                return Task.FromResult(Verification.RetryLater("store_unavailable"));
            }
            if (Override != null) return Task.FromResult(Override);
            var tx = _accounts.SelectMany(a => a.Transactions).FirstOrDefault(t => t.Id == order.TransactionId);
            if (tx == null) return Task.FromResult(new Verification(VerifyState.Rejected, order.ProductId, Reason: "unknown_transaction"));
            if (tx.Deferred) return Task.FromResult(new Verification(VerifyState.Pending, tx.ProductId));
            return Task.FromResult(new Verification(tx.Refunded ? VerifyState.Revoked : VerifyState.Owned, tx.ProductId, IdFor(tx.Id), "sandbox"));
        }

        public Task<IReadOnlyDictionary<string, RightState>?> Status(IReadOnlyList<string> ids, CancellationToken ct)
        {
            if (StatusDown) return Task.FromResult<IReadOnlyDictionary<string, RightState>?>(null);
            var all = _accounts.SelectMany(a => a.Transactions).ToArray();
            IReadOnlyDictionary<string, RightState> map = ids.ToDictionary(id => id, id =>
                all.FirstOrDefault(t => IdFor(t.Id) == id) is { } tx ? (tx.Refunded ? RightState.Revoked : RightState.Owned) : RightState.Unknown);
            return Task.FromResult<IReadOnlyDictionary<string, RightState>?>(map);
        }
    }

    internal enum Tap { Pay, Cancel, Defer, Nothing }

    /// <summary>The store SDK inside one run of the app, over a shared <see cref="StoreAccount"/>.</summary>
    internal sealed class ScriptedStore : IStoreGateway
    {
        private readonly StoreAccount _account;
        public Tap Next = Tap.Pay;
        public StoreCall ConnectResult = StoreCall.Success;
        public StoreCall SyncResult = StoreCall.Success;
        public StoreCallStatus Orders = StoreCallStatus.Ok;
        public StoreCallStatus Products = StoreCallStatus.Ok;
        public string Price = "$3.99";
        public int DuplicateCallbacks;
        public bool FinalizeHangs;
        public int FinalizeFailures;
        /// <summary>When set, orders arrive only after this completes (a slow store).</summary>
        public Task? OrdersGate;

        /// <summary>The connection broke after it had worked.</summary>
        public bool Lost;
        /// <summary>The most order questions that were open at the same time: a real store answers them through one shared event.</summary>
        public int OrdersOpenAtOnce;
        private int _ordersOpen;

        public ScriptedStore(StoreAccount account) => _account = account;
        public string Store => "apple";
        public event Action<StoreOrder>? OrderPaid;
        public event Action<string>? OrderDeferred;
        public event Action<StoreFailure>? PurchaseFailed;

        public Task<StoreCall> Connect(CancellationToken ct) => Task.FromResult(Lost ? new StoreCall(StoreCallStatus.Unavailable, "lost") : ConnectResult);

        public Task<ProductsFetch> FetchProducts(IReadOnlyList<StoreProduct> products, CancellationToken ct) => Task.FromResult(new ProductsFetch(Products,
            Products == StoreCallStatus.Ok ? products.Select(p => new StoreListing(p.Id, Price, p.Consumable)).ToArray() : Array.Empty<StoreListing>()));

        public async Task<OrdersFetch> FetchOrders(CancellationToken ct)
        {
            OrdersOpenAtOnce = Math.Max(OrdersOpenAtOnce, ++_ordersOpen);
            if (OrdersGate != null) await OrdersGate;
            _ordersOpen--;
            if (Orders != StoreCallStatus.Ok) return OrdersFetch.Failed(Orders, "fetch");
            // Like StoreKit and Play: refunded and deferred transactions are not listed as purchases.
            var live = _account.Transactions.Where(t => !t.Refunded && !t.Deferred).ToArray();
            return new OrdersFetch(StoreCallStatus.Ok, live.Where(t => t.Finalized).Select(Order).ToArray(), live.Where(t => !t.Finalized).Select(Order).ToArray());
        }

        public Task<StoreCall> SyncAccount(CancellationToken ct) => Task.FromResult(SyncResult);

        public void StartPurchase(string productId)
        {
            if (Next == Tap.Nothing) return;
            if (Next == Tap.Cancel)
            {
                PurchaseFailed?.Invoke(new StoreFailure(productId, StoreFailureKind.Cancelled));
                return;
            }
            if (_account.Transactions.Any(t => t.ProductId == productId && !t.Refunded))
            {
                PurchaseFailed?.Invoke(new StoreFailure(productId, StoreFailureKind.AlreadyOwned));
                return;
            }
            var tx = new StoreAccount.Tx { Id = "tx" + (_account.Transactions.Count + 1), ProductId = productId, Deferred = Next == Tap.Defer };
            _account.Transactions.Add(tx);
            if (tx.Deferred)
            {
                OrderDeferred?.Invoke(productId);
                return;
            }
            _account.Charges++;
            Deliver(tx);
        }

        public void Approve(StoreAccount.Tx tx)
        {
            tx.Deferred = false;
            _account.Charges++;
            Deliver(tx);
        }

        public void Deliver(StoreAccount.Tx tx)
        {
            for (var i = 0; i <= DuplicateCallbacks; i++) OrderPaid?.Invoke(Order(tx));
        }

        public Task<StoreCall> Finalize(StoreOrder order, CancellationToken ct)
        {
            if (FinalizeHangs) return new TaskCompletionSource<StoreCall>().Task;
            var tx = _account.Transactions.Single(t => t.Id == order.TransactionId);
            tx.FinalizeCalls++;
            if (FinalizeFailures > 0)
            {
                FinalizeFailures--;
                return Task.FromResult(new StoreCall(StoreCallStatus.Unavailable, "finalize"));
            }
            tx.Finalized = true;
            return Task.FromResult(StoreCall.Success);
        }

        private static StoreOrder Order(StoreAccount.Tx t) => new StoreOrder(t.ProductId, t.Id, "receipt");
    }

    /// <summary>The save on disk: survives a kill, not a reinstall.</summary>
    internal sealed class Disk
    {
        public string Json = SaveCodec.ToJson(SaveData.New());
        public bool Full;
        public bool WriteHangs;
        public int Writes;
    }

    /// <summary>One run of the app over a disk, a store account and the server. Killing it is simply building another one.</summary>
    internal sealed class AppRun
    {
        public readonly ScriptedStore Store;
        public readonly PurchaseCoordinator Purchases;
        public readonly List<GrantInfo> Grants = new List<GrantInfo>();
        public readonly List<string> Revocations = new List<string>();
        public readonly List<TimeSpan> Waits = new List<TimeSpan>();
        public SaveData Save;

        public AppRun(Disk disk, StoreAccount account, IEntitlementVerifier server, Func<TimeSpan, Task>? delay = null)
        {
            Save = SaveCodec.FromJson(disk.Json);
            Store = new ScriptedStore(account);
            var policy = new PurchasePolicy();
            Purchases = new PurchaseCoordinator(Store, server, policy, (t, _) =>
            {
                // The payment-sheet limit only elapses when a test asks for it.
                if (delay != null) return delay(t);
                if (t == policy.PaymentSheetLimit) return new TaskCompletionSource<bool>().Task;
                Waits.Add(t);
                return Task.CompletedTask;
            }, () => 1000);
            Purchases.Attach(new SaveJournal(() => Save, change =>
            {
                Save = change(Save);
                if (disk.WriteHangs) return new TaskCompletionSource<bool>().Task;
                if (disk.Full) throw new System.IO.IOException("disk full");
                disk.Json = SaveCodec.ToJson(Save);
                disk.Writes++;
                return Task.CompletedTask;
            }));
            Purchases.Granted += Grants.Add;
            Purchases.Revoked += Revocations.Add;
        }

        public bool OwnsPack => Entitlements.OwnsPack(Save, StoreCatalog.Pack1);
    }
}
