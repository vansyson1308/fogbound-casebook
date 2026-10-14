using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Fogbound.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace Fogbound.Runtime
{
    public sealed record CaseIndexEntry(string Id, int Chapter, int Order, bool Free, int Par, string Path);

    /// <summary>
    /// Loads case JSON shipped in StreamingAssets (index.json lists them; Android can't enumerate the folder).
    /// DECISION: paid packs move to Addressables in M4; until then only free cases are listed.
    /// </summary>
    public sealed class CaseRepository
    {
        private readonly Dictionary<string, CaseData> _cache = new Dictionary<string, CaseData>();
        private readonly List<CaseIndexEntry> _index = new List<CaseIndexEntry>();

        public IReadOnlyList<CaseIndexEntry> Index => _index;

        /// <summary>Synchronous lookup of an already-loaded case (the mock actor uses it).</summary>
        public CaseData Find(string caseId) => caseId != null && _cache.TryGetValue(caseId, out var c) ? c : null;

        public async Awaitable LoadIndex(CancellationToken ct)
        {
            var json = await ReadStreamingAsset("cases/index.json", ct);
            _index.Clear();
            foreach (var e in JObject.Parse(json)["cases"] ?? new JArray())
            {
                var path = (string)e["path"];
                if (string.IsNullOrEmpty(path)) continue;
                _index.Add(new CaseIndexEntry((string)e["id"], (int)e["chapter"], (int)e["order"], (bool)e["free"], (int)e["par"], path));
            }
            _index.Sort((a, b) => a.Chapter != b.Chapter ? a.Chapter.CompareTo(b.Chapter) : a.Order.CompareTo(b.Order));
        }

        public async Awaitable<CaseData> Load(string caseId, CancellationToken ct)
        {
            if (_cache.TryGetValue(caseId, out var cached)) return cached;
            var entry = _index.Find(e => e.Id == caseId) ?? throw new KeyNotFoundException($"Case '{caseId}' is not in the index.");
            var data = CaseLoader.FromJson(await ReadStreamingAsset(entry.Path, ct));
            _cache[caseId] = data;
            return data;
        }

        /// <summary>Reads a text file from StreamingAssets on every platform (Android/WebGL need UnityWebRequest).</summary>
        public static async Awaitable<string> ReadStreamingAsset(string relativePath, CancellationToken ct)
        {
            var path = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!path.Contains("://") && !path.Contains(":///"))
                return await File.ReadAllTextAsync(path, ct);
            using var req = UnityWebRequest.Get(path);
            await req.SendWebRequest();
            ct.ThrowIfCancellationRequested();
            if (req.result != UnityWebRequest.Result.Success)
                throw new IOException($"Could not read {relativePath}: {req.error}");
            return req.downloadHandler.text;
        }
    }
}
