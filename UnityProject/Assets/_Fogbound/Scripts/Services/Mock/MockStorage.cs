#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Fogbound.Services
{
    /// <summary>
    /// In-memory key/value store. With a directory it also persists each key as &lt;dir&gt;/&lt;key&gt;.json
    /// (atomic write via a temp file), so saves survive scene reloads and Editor restarts.
    /// DECISION: file I/O is synchronous and the returned tasks are already completed — saves are a few KB, and it
    /// keeps callers free of sync-context deadlocks in Editor tests.
    /// </summary>
    public sealed class MockStorage : IStorage
    {
        private static readonly Regex SafeKey = new Regex("^[A-Za-z0-9_.-]{1,96}$");

        private readonly Dictionary<string, string> _memory = new Dictionary<string, string>();
        private readonly string? _directory;

        public MockStorage(string? directory = null)
        {
            _directory = directory;
            if (_directory != null) Directory.CreateDirectory(_directory);
        }

        public Task<string?> Get(string key)
        {
            Validate(key);
            if (_memory.TryGetValue(key, out var cached)) return Task.FromResult<string?>(cached);
            if (_directory == null) return Task.FromResult<string?>(null);
            var path = PathFor(key);
            if (!File.Exists(path)) return Task.FromResult<string?>(null);
            var json = File.ReadAllText(path);
            _memory[key] = json;
            return Task.FromResult<string?>(json);
        }

        public Task DeleteAll()
        {
            _memory.Clear();
            if (_directory != null && Directory.Exists(_directory))
                foreach (var f in Directory.GetFiles(_directory)) File.Delete(f);
            return Task.CompletedTask;
        }

        public Task Set(string key, string json)
        {
            Validate(key);
            if (json == null) throw new ArgumentNullException(nameof(json));
            _memory[key] = json;
            if (_directory == null) return Task.CompletedTask;
            var path = PathFor(key);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
            return Task.CompletedTask;
        }

        private string PathFor(string key) => Path.Combine(_directory!, key + ".json");

        private static void Validate(string key)
        {
            if (key == null || !SafeKey.IsMatch(key)) throw new ArgumentException($"Invalid storage key '{key}'.", nameof(key));
        }
    }
}
