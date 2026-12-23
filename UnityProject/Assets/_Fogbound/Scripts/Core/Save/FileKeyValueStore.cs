#nullable enable
using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace Fogbound.Core
{
    /// <summary>
    /// One file per key that survives being killed at any point. A write goes to <c>.tmp</c> and is flushed to the
    /// device, the old file becomes <c>.bak</c>, then <c>.tmp</c> takes its place. A read that finds the main file
    /// missing or cut short falls back to the finished <c>.tmp</c>, then to <c>.bak</c>.
    /// </summary>
    public sealed class FileKeyValueStore
    {
        private static readonly Regex SafeKey = new Regex("^[A-Za-z0-9_.-]{1,96}$");
        private readonly string _directory;

        public FileKeyValueStore(string directory)
        {
            _directory = directory ?? throw new ArgumentNullException(nameof(directory));
            Directory.CreateDirectory(_directory);
        }

        public string? Read(string key)
        {
            var path = PathFor(key);
            foreach (var candidate in new[] { path, path + ".tmp", path + ".bak" })
                if (Whole(candidate) is { } text && Parses(text)) return text;
            // Nothing readable: hand back the damaged text so the caller can keep a copy and say so.
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        public void Write(string key, string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            var path = PathFor(key);
            var tmp = path + ".tmp";
            var bak = path + ".bak";
            using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = new UTF8Encoding(false).GetBytes(json);
                f.Write(bytes, 0, bytes.Length);
                f.Flush(true);
            }
            if (File.Exists(path))
            {
                // Keep the last good copy; a damaged main file never replaces a good backup.
                if (Whole(path) != null)
                {
                    if (File.Exists(bak)) File.Delete(bak);
                    File.Move(path, bak);
                }
                else File.Delete(path);
            }
            File.Move(tmp, path);
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            foreach (var f in new[] { path, path + ".tmp", path + ".bak" })
                if (File.Exists(f)) File.Delete(f);
        }

        public void DeleteAll(Func<string, bool>? keep = null)
        {
            foreach (var f in Directory.GetFiles(_directory))
            {
                var name = Path.GetFileName(f);
                var key = name.EndsWith(".tmp", StringComparison.Ordinal) || name.EndsWith(".bak", StringComparison.Ordinal) ? name.Substring(0, name.Length - 4) : name;
                if (key.EndsWith(".json", StringComparison.Ordinal)) key = key.Substring(0, key.Length - 5);
                if (keep == null || !keep(key)) File.Delete(f);
            }
        }

        /// <summary>The file's text when it holds a complete JSON value (all saves are JSON), else null.</summary>
        private static string? Whole(string path)
        {
            if (!File.Exists(path)) return null;
            var text = File.ReadAllText(path);
            var t = text.Trim();
            if (t.Length == 0 || t[0] == '\0') return null;
            var open = t[0];
            var close = t[t.Length - 1];
            if (open == '{') return close == '}' ? text : null;
            if (open == '[') return close == ']' ? text : null;
            return text;
        }

        private static bool Parses(string text)
        {
            try
            {
                Newtonsoft.Json.Linq.JToken.Parse(text);
                return true;
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return false;
            }
        }

        private string PathFor(string key)
        {
            if (key == null || !SafeKey.IsMatch(key)) throw new ArgumentException($"Invalid storage key '{key}'.", nameof(key));
            return Path.Combine(_directory, key + ".json");
        }
    }
}
