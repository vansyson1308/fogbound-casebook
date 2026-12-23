#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;

namespace Fogbound.Services
{
    /// <summary>
    /// A practice shop for the Editor, tests and explicit dev builds: the real <see cref="PurchaseCoordinator"/> over a
    /// store that always pays and a server that always agrees. Never evidence of a working sale, and never reachable in
    /// a release build (<see cref="BuildProfile.Commerce"/>).
    /// </summary>
    public sealed class MockPurchases : IPurchases
    {
        public static readonly IReadOnlyDictionary<string, string> Prices = new Dictionary<string, string>
        {
            ["pack1_lamplighter"] = "$3.99 (test)",
        };

        private readonly Till _till = new Till();
        private readonly PurchaseCoordinator _coordinator;

        public MockPurchases() => _coordinator = new PurchaseCoordinator(_till, new Agree());

        /// <summary>When set, the next Buy fails with this error (tests).</summary>
        public string? FailNext { get => _till.FailNext; set => _till.FailNext = value; }

        /// <summary>When set, the next Buy waits for approval instead of paying (tests).</summary>
        public bool DeferNext { get => _till.DeferNext; set => _till.DeferNext = value; }

        /// <summary>What the pretend store account has paid for.</summary>
        public IReadOnlyList<string> Paid => _till.Paid.Select(o => o.ProductId).ToArray();

        public bool Configured => true;
        public void Attach(IEntitlementJournal journal) => _coordinator.Attach(journal);
        public Task<CatalogResult> Catalog(CancellationToken ct) => _coordinator.Catalog(ct);
        public Task<BuyResult> Buy(string productId, CancellationToken ct) => _coordinator.Buy(productId, ct);
        public Task<RestoreResult> Restore(CancellationToken ct) => _coordinator.Restore(ct);
        public Task Reconcile(CancellationToken ct) => _coordinator.Reconcile(ct);
        public event Action<GrantInfo>? Granted { add => _coordinator.Granted += value; remove => _coordinator.Granted -= value; }
        public event Action<string>? Revoked { add => _coordinator.Revoked += value; remove => _coordinator.Revoked -= value; }

        private sealed class Till : IStoreGateway
        {
            public readonly List<StoreOrder> Paid = new List<StoreOrder>();
            private readonly List<StoreOrder> _pending = new List<StoreOrder>();
            public string? FailNext;
            public bool DeferNext;

            public string Store => "mock";
            public Task<StoreCall> Connect(CancellationToken ct) => Task.FromResult(StoreCall.Success);
            public Task<StoreCall> SyncAccount(CancellationToken ct) => Task.FromResult(StoreCall.Success);

            public Task<ProductsFetch> FetchProducts(IReadOnlyList<StoreProduct> products, CancellationToken ct) =>
                Task.FromResult(new ProductsFetch(StoreCallStatus.Ok, products.Where(p => Prices.ContainsKey(p.Id))
                    .Select(p => new StoreListing(p.Id, Prices[p.Id], p.Consumable)).ToArray()));

            public Task<OrdersFetch> FetchOrders(CancellationToken ct) =>
                Task.FromResult(new OrdersFetch(StoreCallStatus.Ok, Paid.Except(_pending).ToArray(), _pending.ToArray()));

            public void StartPurchase(string productId)
            {
                if (FailNext is { } error)
                {
                    FailNext = null;
                    PurchaseFailed?.Invoke(new StoreFailure(productId, error == "cancelled" ? StoreFailureKind.Cancelled : StoreFailureKind.Other, error));
                    return;
                }
                if (DeferNext)
                {
                    DeferNext = false;
                    OrderDeferred?.Invoke(productId);
                    return;
                }
                var order = new StoreOrder(productId, "mock-" + productId, "mock-receipt");
                Paid.Add(order);
                _pending.Add(order);
                OrderPaid?.Invoke(order);
            }

            public Task<StoreCall> Finalize(StoreOrder order, CancellationToken ct)
            {
                _pending.RemoveAll(o => o.TransactionId == order.TransactionId);
                return Task.FromResult(StoreCall.Success);
            }

            public event Action<StoreOrder>? OrderPaid;
            public event Action<string>? OrderDeferred;
            public event Action<StoreFailure>? PurchaseFailed;
        }

        private sealed class Agree : IEntitlementVerifier
        {
            public Task<Verification> Verify(string store, StoreOrder order, CancellationToken ct) =>
                Task.FromResult(new Verification(VerifyState.Owned, order.ProductId, "mock-right-" + order.ProductId, "mock"));

            public Task<IReadOnlyDictionary<string, RightState>?> Status(IReadOnlyList<string> entitlementIds, CancellationToken ct) =>
                Task.FromResult<IReadOnlyDictionary<string, RightState>?>(entitlementIds.ToDictionary(id => id, _ => RightState.Owned));
        }
    }

    public sealed class MockLeaderboard : ILeaderboard
    {
        private readonly Dictionary<string, List<(string name, int score, bool assisted)>> _boards =
            new Dictionary<string, List<(string, int, bool)>>();

        private readonly string _playerName;

        public MockLeaderboard(string playerName)
        {
            _playerName = playerName;
        }

        public Task Submit(string boardId, int score, LeaderboardMeta meta)
        {
            if (!_boards.TryGetValue(boardId, out var list)) _boards[boardId] = list = new List<(string, int, bool)>();
            list.Add((_playerName, score, meta.Assisted));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<Entry>> Top(string boardId, int n)
        {
            if (!_boards.TryGetValue(boardId, out var list)) return Task.FromResult<IReadOnlyList<Entry>>(new Entry[0]);
            IReadOnlyList<Entry> top = list.OrderByDescending(e => e.score).Take(n)
                .Select((e, i) => new Entry(i + 1, e.name, e.score, e.assisted)).ToArray();
            return Task.FromResult(top);
        }
    }
}
