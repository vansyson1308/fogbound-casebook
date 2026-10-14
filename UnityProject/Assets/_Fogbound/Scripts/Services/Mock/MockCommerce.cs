#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Fogbound.Services
{
    /// <summary>Every product of the game's catalog at placeholder prices; every purchase succeeds in the Editor.</summary>
    public sealed class MockPurchases : IPurchases
    {
        public static readonly IReadOnlyDictionary<string, string> Prices = new Dictionary<string, string>
        {
            ["pack1_lamplighter"] = "$4.99", ["seasonal_xmas"] = "$2.99", ["hints_10"] = "$0.99", ["decor_gaslight"] = "$1.99",
            ["outfit_scarf"] = "$0.99", ["outfit_bowtie"] = "$0.49",
        };

        private readonly HashSet<string> _owned = new HashSet<string>();

        /// <summary>When set, the next Buy fails with this error (tests).</summary>
        public string? FailNext { get; set; }

        public Task<IReadOnlyList<Product>> Catalog() => Task.FromResult<IReadOnlyList<Product>>(
            Core.StoreCatalog.Products.Select(p => new Product(p.Id, "ui.shop." + p.Id, Prices.TryGetValue(p.Id, out var price) ? price : "$0.99", p.Consumable)).ToArray());

        public Task<PurchaseResult> Buy(string id)
        {
            var product = Core.StoreCatalog.Find(id);
            if (product == null) return Task.FromResult(new PurchaseResult(false, id, "unknown_product"));
            if (FailNext != null)
            {
                var error = FailNext;
                FailNext = null;
                return Task.FromResult(new PurchaseResult(false, id, error));
            }
            if (!product.Consumable) _owned.Add(id);
            Granted?.Invoke(id);
            return Task.FromResult(new PurchaseResult(true, id));
        }

        public Task<IReadOnlyList<string>> Owned() => Task.FromResult<IReadOnlyList<string>>(_owned.ToArray());

        public Task<IReadOnlyList<string>> Restore() => Owned();

        public event System.Action<string>? Granted;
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
