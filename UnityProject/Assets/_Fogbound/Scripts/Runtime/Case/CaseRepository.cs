using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using Fogbound.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace Fogbound.Runtime
{
    /// <param name="Pack">Content pack id for paid cases (loaded from Addressables once installed); null for free cases.</param>
    /// <param name="ArtPending">The case still uses stand-in art (docs/ART_REQUESTS.md): its pack is not sold yet.</param>
    public sealed record CaseIndexEntry(string Id, int Chapter, int Order, bool Free, int Par, string Path, string Pack = null, bool ArtPending = false)
    {
        public bool InPack => !string.IsNullOrEmpty(Pack);
    }

    public sealed class PackNotInstalledException : Exception
    {
        public PackNotInstalledException(string caseId, string pack) : base($"Case '{caseId}' is in pack '{pack}', which is not installed.") { }
    }

    /// <summary>
    /// Loads case JSON shipped in StreamingAssets (index.json lists them; Android can't enumerate the folder).
    /// DECISION: paid packs move to Addressables in M4; until then only free cases are listed.
    /// </summary>
    public sealed class CaseRepository
    {
        private readonly Dictionary<string, CaseData> _cache = new Dictionary<string, CaseData>();
        private readonly List<CaseIndexEntry> _index = new List<CaseIndexEntry>();
        private readonly List<CaseIndexEntry> _minis = new List<CaseIndexEntry>();

        /// <summary>Story cases (Case select), in chapter/order.</summary>
        public IReadOnlyList<CaseIndexEntry> Index => _index;

        /// <summary>Morning Edition minis shipped in this build.</summary>
        public IReadOnlyList<CaseIndexEntry> Minis => _minis;

        /// <summary>A pack with any case still on stand-in art.</summary>
        public bool PackArtPending(string pack) => _index.Any(e => e.Pack == pack && e.ArtPending);

        /// <summary>Synchronous lookup of an already-loaded case (the mock actor uses it).</summary>
        public CaseData Find(string caseId) => caseId != null && _cache.TryGetValue(caseId, out var c) ? c : null;

        public async Awaitable LoadIndex(CancellationToken ct)
        {
            Read(await ReadStreamingAsset("cases/index.json", ct), "cases", _index);
            // Minis are optional in a build (none before M3); a missing index means no Morning Edition content.
            string minis = null;
            try
            {
                minis = await ReadStreamingAsset("minis/index.json", ct);
            }
            catch (IOException)
            {
                Debug.LogWarning("[content] no minis/index.json in StreamingAssets; Morning Edition has no content");
            }
            if (minis != null) Read(minis, "minis", _minis);
        }

        private static void Read(string json, string key, List<CaseIndexEntry> into)
        {
            into.Clear();
            foreach (var e in JObject.Parse(json)[key] ?? new JArray())
            {
                var path = (string)e["path"];
                var pack = (string)e["pack"];
                if (string.IsNullOrEmpty(path) && string.IsNullOrEmpty(pack)) continue;
                into.Add(new CaseIndexEntry((string)e["id"], (int)e["chapter"], (int)e["order"], (bool)e["free"], (int)e["par"], path, pack,
                    (bool?)e["artPending"] ?? false));
            }
            into.Sort((a, b) => a.Chapter != b.Chapter ? a.Chapter.CompareTo(b.Chapter) : a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Id, b.Id));
        }

        public async Awaitable<CaseData> Load(string caseId, CancellationToken ct)
        {
            if (_cache.TryGetValue(caseId, out var cached)) return cached;
            var entry = _index.Find(e => e.Id == caseId) ?? _minis.Find(e => e.Id == caseId)
                        ?? throw new KeyNotFoundException($"Case '{caseId}' is not in the index.");
            if (entry.InPack) throw new PackNotInstalledException(caseId, entry.Pack);
            var data = CaseLoader.FromJson(await ReadStreamingAsset(entry.Path, ct));
            _cache[caseId] = data;
            return data;
        }

        /// <summary>Adds a case shipped in an installed pack (JSON from Addressables). Returns its id.</summary>
        public string RegisterPackCase(string json)
        {
            var data = CaseLoader.FromJson(json);
            _cache[data.Id] = data;
            return data.Id;
        }

        public bool IsLoaded(string caseId) => _cache.ContainsKey(caseId);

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
