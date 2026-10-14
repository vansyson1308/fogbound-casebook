#nullable enable
using System;
using System.Threading.Tasks;
using Fogbound.Core;
using UnityEngine;

namespace Fogbound.Services
{
    /// <summary>
    /// Loads and writes <see cref="SaveData"/> through <see cref="IStorage"/>. Holds the latest snapshot;
    /// every change produces a new immutable SaveData.
    /// </summary>
    public sealed class SaveStore
    {
        public const string CorruptBackupKey = SaveData.StorageKey + "_corrupt";

        private readonly IStorage _storage;

        public SaveStore(IStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        public SaveData Current { get; private set; } = SaveData.New();

        /// <summary>True when the last Load found no usable save (first run or reset after corruption).</summary>
        public bool IsFresh { get; private set; } = true;

        public event Action<SaveData>? Changed;

        /// <summary>Reads the save; a missing save starts fresh, an unreadable one is backed up and replaced.</summary>
        public async Task<SaveData> Load()
        {
            var json = await _storage.Get(SaveData.StorageKey);
            if (json == null)
            {
                Current = SaveData.New();
                IsFresh = true;
                return Current;
            }
            try
            {
                Current = SaveCodec.FromJson(json);
                IsFresh = false;
            }
            catch (SaveFormatException e)
            {
                Debug.LogError($"[save] unreadable save backed up to '{CorruptBackupKey}' and reset: {e.Message}");
                await _storage.Set(CorruptBackupKey, json);
                Current = SaveData.New();
                IsFresh = true;
            }
            return Current;
        }

        /// <summary>Replaces the snapshot and writes it.</summary>
        public async Task Save(SaveData data)
        {
            Current = data ?? throw new ArgumentNullException(nameof(data));
            Changed?.Invoke(Current);
            await _storage.Set(SaveData.StorageKey, SaveCodec.ToJson(Current));
        }

        public Task Update(Func<SaveData, SaveData> change) => Save(change(Current));
    }
}
