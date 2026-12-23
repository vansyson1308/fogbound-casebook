#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Fogbound.Core
{
    /// <summary>Entitlements kept inside the player's save. <paramref name="update"/> must complete only once the save is on disk.</summary>
    public sealed class SaveJournal : IEntitlementJournal
    {
        private readonly Func<SaveData> _current;
        private readonly Func<Func<SaveData, SaveData>, Task> _update;
        // Rights that are in memory but whose write failed: still "new" when the retry succeeds.
        private readonly HashSet<string> _unwritten = new HashSet<string>();

        public SaveJournal(Func<SaveData> current, Func<Func<SaveData, SaveData>, Task> update)
        {
            _current = current ?? throw new ArgumentNullException(nameof(current));
            _update = update ?? throw new ArgumentNullException(nameof(update));
        }

        public IReadOnlyDictionary<string, EntitlementRecord> Records => _current().Entitlements;

        public bool Owns(string productId) => Entitlements.Owns(_current(), productId);

        public async Task<bool> Grant(string productId, EntitlementRecord record)
        {
            var save = _current();
            var held = save.Entitlements.TryGetValue(productId, out var old) && old.EntitlementId == record.EntitlementId;
            var isNew = !Entitlements.Owns(save, productId) || _unwritten.Contains(record.EntitlementId);
            if (held && !isNew) return false;
            _unwritten.Add(record.EntitlementId);
            await _update(d => Entitlements.Grant(d, productId, record));
            _unwritten.Remove(record.EntitlementId);
            return isNew;
        }

        public async Task<bool> Revoke(string productId, string entitlementId)
        {
            if (ReferenceEquals(Entitlements.Revoke(_current(), productId, entitlementId), _current())) return false;
            await _update(d => Entitlements.Revoke(d, productId, entitlementId));
            return true;
        }
    }
}
