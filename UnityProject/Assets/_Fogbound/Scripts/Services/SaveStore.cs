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
        private Task _writing = Task.CompletedTask;
        private bool _closed;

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

        /// <summary>
        /// Replaces the snapshot and writes it. The task completes once a write that includes this change is on disk, and
        /// fails when it is not. Writes run one after another, each with the newest snapshot, so an older save can never
        /// overwrite a newer one.
        /// </summary>
        public Task Save(SaveData data)
        {
            // Failing is the honest answer: a purchase that arrives now must stay open for the next start.
            if (_closed) return Task.FromException(new InvalidOperationException("the save is closed: its data is being deleted"));
            Current = data ?? throw new ArgumentNullException(nameof(data));
            Changed?.Invoke(Current);
            return _writing = WriteAfter(_writing);
        }

        private async Task WriteAfter(Task previous)
        {
            if (!previous.IsCompleted)
            {
                try
                {
                    await previous;
                }
                catch (Exception)
                {
                    // Reported to whoever asked for that write; this one tries again with everything in it.
                }
            }
            await _storage.Set(SaveData.StorageKey, SaveCodec.ToJson(Current));
        }

        public Task Update(Func<SaveData, SaveData> change) => Save(change(Current));

        /// <summary>
        /// "Delete my data", before anything is deleted: memory goes back to a first launch and this store never writes
        /// again, so nothing old can come back while the slower places are being cleared. Completes once a write that
        /// was already on its way has ended.
        /// </summary>
        public async Task Close()
        {
            _closed = true;
            Current = SaveData.New();
            IsFresh = true;
            try
            {
                await _writing;
            }
            catch (Exception)
            {
                // Reported to whoever asked for that write.
            }
        }
    }
}
