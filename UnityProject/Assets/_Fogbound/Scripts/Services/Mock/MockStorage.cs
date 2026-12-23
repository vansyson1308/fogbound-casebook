#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Fogbound.Services
{
    /// <summary>In-memory key/value store for tests; with a directory it is the shipping <see cref="LocalStorage"/>.</summary>
    public sealed class MockStorage : IStorage
    {
        private readonly Dictionary<string, string> _memory = new Dictionary<string, string>();
        private readonly LocalStorage? _disk;

        public MockStorage(string? directory = null)
        {
            if (directory != null) _disk = new LocalStorage(directory);
        }

        public Task<string?> Get(string key) =>
            _disk != null ? _disk.Get(key) : Task.FromResult(_memory.TryGetValue(key, out var v) ? v : null);

        public Task Set(string key, string json)
        {
            if (_disk != null) return _disk.Set(key, json);
            _memory[key] = json ?? throw new ArgumentNullException(nameof(json));
            return Task.CompletedTask;
        }

        public Task DeleteAll()
        {
            _memory.Clear();
            return _disk != null ? _disk.DeleteAll() : Task.CompletedTask;
        }
    }
}
