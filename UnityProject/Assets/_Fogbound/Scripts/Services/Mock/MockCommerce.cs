#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Fogbound.Services
{
    /// <summary>Static catalog (Design Bible §6 prices); every purchase succeeds in the Editor.</summary>
    public sealed class MockPurchases : IPurchases
    {
        public static readonly IReadOnlyList<Product> DefaultCatalog = new[]
        {
            new Product("full_casebook", "ui.shop.full_casebook", "$4.99", false),
            new Product("pack1", "ui.shop.pack1", "$3.99", false),
            new Product("hints10", "ui.shop.hints10", "$0.99", true),
        };

        private readonly HashSet<string> _owned = new HashSet<string>();

        public Task<IReadOnlyList<Product>> Catalog() => Task.FromResult(DefaultCatalog);

        public Task<PurchaseResult> Buy(string id)
        {
            var product = DefaultCatalog.FirstOrDefault(p => p.Id == id);
            if (product == null) return Task.FromResult(new PurchaseResult(false, id, "unknown_product"));
            if (!product.Consumable) _owned.Add(id);
            return Task.FromResult(new PurchaseResult(true, id));
        }

        public Task<IReadOnlyList<string>> Owned() => Task.FromResult<IReadOnlyList<string>>(_owned.ToArray());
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
