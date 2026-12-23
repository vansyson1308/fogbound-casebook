#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Fogbound.Core
{
    /// <summary>Time limits and retry policy. Tests shorten them.</summary>
    public sealed record PurchasePolicy
    {
        public int VerifyAttempts { get; init; } = 3;
        public TimeSpan FirstRetryDelay { get; init; } = TimeSpan.FromSeconds(1);
        public TimeSpan MaxRetryDelay { get; init; } = TimeSpan.FromSeconds(8);
        /// <summary>How long a Buy waits for the payment sheet before handing control back. Late results are still delivered.</summary>
        public TimeSpan PaymentSheetLimit { get; init; } = TimeSpan.FromMinutes(5);
    }

    /// <summary>
    /// The only path from a store payment to a playable pack: paid → verified by the server → saved on disk →
    /// finalized with the store. The pack is installed afterwards by the shop. Every step may be repeated, so being
    /// killed anywhere converges to one right and no second payment. All calls run on one thread (Unity's main thread).
    /// </summary>
    public sealed class PurchaseCoordinator : IPurchases
    {
        private readonly IStoreGateway _store;
        private readonly IEntitlementVerifier _verifier;
        private readonly PurchasePolicy _policy;
        private readonly Func<TimeSpan, CancellationToken, Task> _delay;
        private readonly Func<long> _nowMs;

        // One delivery per transaction: a repeated callback joins the running one instead of starting another.
        private readonly Dictionary<string, Task<BuyResult>> _deliveries = new Dictionary<string, Task<BuyResult>>();
        // One payment per product: a second tap joins the running purchase.
        private readonly Dictionary<string, Task<BuyResult>> _buys = new Dictionary<string, Task<BuyResult>>();
        private readonly Dictionary<string, TaskCompletionSource<BuyResult>> _sheets = new Dictionary<string, TaskCompletionSource<BuyResult>>();
        // Paid orders not delivered yet (server down, disk full): retried before any new payment is offered.
        private readonly Dictionary<string, StoreOrder> _open = new Dictionary<string, StoreOrder>();
        private readonly HashSet<string> _finalized = new HashSet<string>();

        private IEntitlementJournal? _journal;
        private Task<StoreCall>? _connecting;
        private Task? _reconciling;
        private readonly SemaphoreSlim _ordersTurn = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim _productsTurn = new SemaphoreSlim(1, 1);
        private IReadOnlyList<StoreListing> _listings = Array.Empty<StoreListing>();

        public PurchaseCoordinator(IStoreGateway store, IEntitlementVerifier verifier, PurchasePolicy? policy = null,
            Func<TimeSpan, CancellationToken, Task>? delay = null, Func<long>? nowMs = null)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
            _policy = policy ?? new PurchasePolicy();
            _delay = delay ?? Task.Delay;
            _nowMs = nowMs ?? (() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            _store.OrderPaid += OnPaid;
            _store.OrderDeferred += id => EndSheet(id, new BuyResult(BuyStatus.Deferred, id, "deferred"));
            _store.PurchaseFailed += OnFailed;
        }

        public bool Configured => true;
        public event Action<GrantInfo>? Granted;
        public event Action<string>? Revoked;

        public void Attach(IEntitlementJournal journal) => _journal = journal ?? throw new ArgumentNullException(nameof(journal));

        private IEntitlementJournal Journal => _journal ?? throw new InvalidOperationException("Attach the entitlement journal before using purchases.");

        // ---------- catalog ----------

        public async Task<CatalogResult> Catalog(CancellationToken ct)
        {
            var connected = await Connect(ct);
            if (!connected.Ok) return new CatalogResult(connected.Status, Array.Empty<StoreListing>());
            var wanted = StoreCatalog.Products.Where(p => p.OnSale).ToArray();
            var fetch = await InTurn(_productsTurn, () => _store.FetchProducts(wanted, ct), ct);
            // Without the store's own price there is nothing to show: never a guess, never a cached figure.
            _listings = fetch.Status == StoreCallStatus.Ok
                ? fetch.Products.Where(l => !string.IsNullOrWhiteSpace(l.PriceText) && wanted.Any(p => p.Id == l.ProductId)).ToArray()
                : Array.Empty<StoreListing>();
            return new CatalogResult(fetch.Status, _listings);
        }

        private async Task<StoreCall> Connect(CancellationToken ct)
        {
            // Only a running attempt is shared. Its result is never remembered: a connection can fail now and work a
            // minute later, or be lost in between, and the gateway answers at once while it holds. The attempt belongs to
            // nobody in particular, so one screen closing does not end it for the others.
            if (!(_connecting is { IsCompleted: false })) _connecting = _store.Connect(CancellationToken.None);
            var result = await _connecting;
            ct.ThrowIfCancellationRequested();
            return result;
        }

        /// <summary>
        /// One question at a time: the store answers through a shared event, so a second question would take the answer
        /// of the first. Not shared either: Restore needs a list made after the account was synchronised.
        /// </summary>
        private static async Task<T> InTurn<T>(SemaphoreSlim turn, Func<Task<T>> ask, CancellationToken ct)
        {
            await turn.WaitAsync(ct);
            try
            {
                return await ask();
            }
            finally
            {
                turn.Release();
            }
        }

        private Task<OrdersFetch> FetchOrders(CancellationToken ct) => InTurn(_ordersTurn, () => _store.FetchOrders(ct), ct);

        // ---------- buying ----------

        public Task<BuyResult> Buy(string productId, CancellationToken ct)
        {
            if (_buys.TryGetValue(productId, out var running)) return running;
            var task = BuyOnce(productId, ct);
            if (!task.IsCompleted)
            {
                _buys[productId] = task;
                _ = Forget(_buys, productId, task);
            }
            return task;
        }

        private async Task<BuyResult> BuyOnce(string productId, CancellationToken ct)
        {
            if (Journal.Owns(productId)) return new BuyResult(BuyStatus.AlreadyOwned, productId);
            var product = StoreCatalog.Find(productId);
            if (product == null || !product.OnSale) return new BuyResult(BuyStatus.Unavailable, productId, "not_on_sale");

            // An earlier payment that was never delivered comes first: the player must not pay twice.
            var unfinished = _open.Values.FirstOrDefault(o => o.ProductId == productId);
            if (unfinished != null) return await Deliver(unfinished, GrantSource.Purchase, paid: true);

            if (_listings.All(l => l.ProductId != productId)) await Catalog(ct);
            if (_listings.All(l => l.ProductId != productId)) return new BuyResult(BuyStatus.Unavailable, productId, "no_price");
            if (Journal.Owns(productId)) return new BuyResult(BuyStatus.AlreadyOwned, productId);

            var sheet = new TaskCompletionSource<BuyResult>();
            _sheets[productId] = sheet;
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
            try
            {
                _store.StartPurchase(productId);
                var first = await Task.WhenAny(sheet.Task, _delay(_policy.PaymentSheetLimit, limit.Token));
                // The sheet outlived the wait: give the shop back. OrderPaid still delivers the result when it comes.
                var result = first == sheet.Task ? await sheet.Task : new BuyResult(BuyStatus.Processing, productId, "sheet_timeout");
                // The store says this account already has it (reinstall, second device): recover it, do not sell it again.
                return result.Reason == AlreadyOwnedReason ? await RecoverOwned(productId, ct) : result;
            }
            finally
            {
                limit.Cancel();
                if (_sheets.TryGetValue(productId, out var current) && current == sheet) _sheets.Remove(productId);
            }
        }

        private const string AlreadyOwnedReason = "already_owned";

        private async Task<BuyResult> RecoverOwned(string productId, CancellationToken ct)
        {
            var restored = await Restore(ct);
            if (Journal.Owns(productId)) return new BuyResult(BuyStatus.AlreadyOwned, productId);
            return new BuyResult(BuyStatus.Processing, productId, restored.Reason.Length > 0 ? restored.Reason : AlreadyOwnedReason);
        }

        private void OnPaid(StoreOrder order) => _ = DeliverPaid(order);

        private async Task DeliverPaid(StoreOrder order)
        {
            var result = await Deliver(order, GrantSource.Purchase, paid: true);
            EndSheet(order.ProductId, result);
        }

        private void OnFailed(StoreFailure f)
        {
            var status = f.Kind switch
            {
                StoreFailureKind.Cancelled => BuyStatus.Cancelled,
                StoreFailureKind.Unavailable => BuyStatus.Unavailable,
                _ => BuyStatus.Failed,
            };
            EndSheet(f.ProductId, new BuyResult(status, f.ProductId, f.Kind == StoreFailureKind.AlreadyOwned ? AlreadyOwnedReason : f.Error));
        }

        private void EndSheet(string productId, BuyResult result)
        {
            if (_sheets.TryGetValue(productId, out var sheet)) sheet.TrySetResult(result);
        }

        // ---------- delivery ----------

        /// <summary>
        /// Not cancellable: closing the shop must never abandon a paid order halfway. The verifier and the gateway
        /// bound their own waiting time.
        /// </summary>
        private Task<BuyResult> Deliver(StoreOrder order, GrantSource source, bool paid)
        {
            var key = order.TransactionId.Length > 0 ? order.TransactionId : order.ProductId;
            if (_deliveries.TryGetValue(key, out var running)) return running;
            if (paid && !_finalized.Contains(key)) _open[key] = order;
            var task = DeliverOnce(key, order, source, paid);
            if (!task.IsCompleted)
            {
                _deliveries[key] = task;
                _ = Forget(_deliveries, key, task);
            }
            return task;
        }

        private async Task<BuyResult> DeliverOnce(string key, StoreOrder order, GrantSource source, bool paid)
        {
            var id = order.ProductId;
            var product = StoreCatalog.Find(id);
            // Consumables have no exactly-once ledger in this release, so none is ever credited.
            if (product == null || product.Consumable) return new BuyResult(BuyStatus.Rejected, id, "unsupported_product");

            var check = await VerifyWithRetry(order);
            switch (check.State)
            {
                case VerifyState.Pending:
                    return new BuyResult(BuyStatus.Deferred, id, check.Reason);
                case VerifyState.Retry:
                    return new BuyResult(BuyStatus.Processing, id, check.Reason);
                case VerifyState.Rejected:
                    _open.Remove(key);
                    return new BuyResult(BuyStatus.Rejected, id, check.Reason);
                case VerifyState.Revoked:
                    _open.Remove(key);
                    if (check.EntitlementId.Length > 0 && await Journal.Revoke(id, check.EntitlementId)) Revoked?.Invoke(id);
                    return new BuyResult(BuyStatus.Revoked, id, check.Reason);
            }
            if (check.ProductId != id || check.EntitlementId.Length == 0)
                return new BuyResult(BuyStatus.Processing, id, "bad_verification");

            bool isNew;
            try
            {
                isNew = await Journal.Grant(id, new EntitlementRecord
                {
                    EntitlementId = check.EntitlementId, Store = _store.Store, Environment = check.Environment, GrantedAtMs = _nowMs(),
                });
            }
            catch (Exception)
            {
                // Not on disk → not finalized: the store re-delivers the order at the next launch.
                return new BuyResult(BuyStatus.Processing, id, "save_failed");
            }

            if (paid && !_finalized.Contains(key))
            {
                var done = await FinalizeOrder(order);
                if (done)
                {
                    _finalized.Add(key);
                    _open.Remove(key);
                }
                // Not finalized: the right is already saved and the order stays open, so the next launch tries again.
            }
            Granted?.Invoke(new GrantInfo(id, isNew, source, check.Environment));
            return new BuyResult(BuyStatus.Owned, id);
        }

        /// <summary>Google refunds a purchase that is not acknowledged within three days, so a failure is retried at once and at every launch.</summary>
        private async Task<bool> FinalizeOrder(StoreOrder order)
        {
            var wait = _policy.FirstRetryDelay;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    if ((await _store.Finalize(order, CancellationToken.None)).Ok) return true;
                }
                catch (Exception)
                {
                    // Same as a refusal: try again below.
                }
                if (attempt >= _policy.VerifyAttempts) return false;
                await _delay(wait, CancellationToken.None);
                wait = TimeSpan.FromTicks(Math.Min(wait.Ticks * 2, _policy.MaxRetryDelay.Ticks));
            }
        }

        private async Task<Verification> VerifyWithRetry(StoreOrder order)
        {
            var wait = _policy.FirstRetryDelay;
            for (var attempt = 1; ; attempt++)
            {
                Verification v;
                try
                {
                    v = await _verifier.Verify(_store.Store, order, CancellationToken.None);
                }
                catch (Exception)
                {
                    v = Verification.RetryLater("verifier_error");
                }
                if (v.State != VerifyState.Retry || attempt >= _policy.VerifyAttempts) return v;
                var pause = v.RetryAfterSec > 0 ? TimeSpan.FromSeconds(v.RetryAfterSec) : wait;
                // A long server-side pause is not worth holding the player for: come back at the next launch or tap.
                if (pause > _policy.MaxRetryDelay) return v;
                await _delay(pause, CancellationToken.None);
                wait = TimeSpan.FromTicks(Math.Min(wait.Ticks * 2, _policy.MaxRetryDelay.Ticks));
            }
        }

        // ---------- restore and reconcile ----------

        public async Task<RestoreResult> Restore(CancellationToken ct)
        {
            var connected = await Connect(ct);
            if (!connected.Ok) return RestoreFailed(connected.Status, connected.Error);
            var sync = await _store.SyncAccount(ct);
            var orders = await FetchOrders(ct);
            if (orders.Status != StoreCallStatus.Ok) return RestoreFailed(orders.Status, orders.Error);

            var (fresh, known, waiting, reason) = await DeliverAll(orders);
            if (fresh.Count > 0) return new RestoreResult(RestoreStatus.Restored, fresh);
            if (waiting) return new RestoreResult(RestoreStatus.Processing, fresh, reason);
            if (known) return new RestoreResult(RestoreStatus.AlreadyHere, fresh);
            // "Nothing found" is only true if the store really finished looking.
            return sync.Ok ? new RestoreResult(RestoreStatus.NothingFound, fresh) : RestoreFailed(sync.Status, sync.Error);
        }

        private static RestoreResult RestoreFailed(StoreCallStatus status, string error) =>
            new RestoreResult(status == StoreCallStatus.TimedOut ? RestoreStatus.TimedOut : RestoreStatus.Unavailable, Array.Empty<string>(), error);

        private async Task<(List<string> fresh, bool known, bool waiting, string reason)> DeliverAll(OrdersFetch orders)
        {
            var fresh = new List<string>();
            var known = false;
            var waiting = false;
            var reason = "";
            var all = orders.Pending.Select(o => (order: o, paid: true)).Concat(orders.Confirmed.Select(o => (order: o, paid: false)));
            foreach (var (order, paid) in all)
            {
                var had = Journal.Owns(order.ProductId);
                var r = await Deliver(order, paid ? GrantSource.Purchase : GrantSource.Restore, paid);
                switch (r.Status)
                {
                    case BuyStatus.Owned when had: known = true; break;
                    case BuyStatus.Owned: fresh.Add(order.ProductId); break;
                    case BuyStatus.Processing:
                    case BuyStatus.Deferred:
                        waiting = true;
                        reason = r.Reason;
                        break;
                }
            }
            return (fresh, known, waiting, reason);
        }

        public Task Reconcile(CancellationToken ct)
        {
            if (_reconciling is { IsCompleted: false }) return _reconciling;
            return _reconciling = ReconcileOnce(ct);
        }

        private async Task ReconcileOnce(CancellationToken ct)
        {
            var connected = await Connect(ct);
            if (connected.Ok)
            {
                var orders = await FetchOrders(ct);
                if (orders.Status == StoreCallStatus.Ok) await DeliverAll(orders);
            }
            foreach (var order in _open.Values.ToArray()) await Deliver(order, GrantSource.Purchase, paid: true);
            await RecheckRecords(ct);
        }

        /// <summary>
        /// Asks the server about every recorded right. Only an explicit "revoked" removes one: an empty store list, an
        /// outage or a changed store account never takes a paid pack away from this device.
        /// </summary>
        private async Task RecheckRecords(CancellationToken ct)
        {
            var records = Journal.Records.Where(kv => kv.Value.EntitlementId.Length > 0).ToArray();
            if (records.Length == 0) return;
            IReadOnlyDictionary<string, RightState>? states;
            try
            {
                states = await _verifier.Status(records.Select(kv => kv.Value.EntitlementId).ToArray(), ct);
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                return;
            }
            if (states == null) return;
            foreach (var kv in records)
                if (states.TryGetValue(kv.Value.EntitlementId, out var s) && s == RightState.Revoked && await Journal.Revoke(kv.Key, kv.Value.EntitlementId))
                    Revoked?.Invoke(kv.Key);
        }

        private static async Task Forget(Dictionary<string, Task<BuyResult>> running, string key, Task<BuyResult> task)
        {
            try
            {
                await task;
            }
            catch
            {
                // The caller of the task sees the exception; this only clears the slot.
            }
            finally
            {
                if (running.TryGetValue(key, out var current) && current == task) running.Remove(key);
            }
        }
    }
}
