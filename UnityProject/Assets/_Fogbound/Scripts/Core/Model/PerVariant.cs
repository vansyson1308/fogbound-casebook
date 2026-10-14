#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fogbound.Core
{
    /// <summary>Lookup helpers for per-variant maps such as {"A": "...", "all": "..."}.</summary>
    public static class PerVariant
    {
        /// <summary>Value for <paramref name="variant"/>, else the "all" entry, else null.</summary>
        public static string? Get(IReadOnlyDictionary<string, string>? map, string variant)
        {
            if (map == null) return null;
            if (map.TryGetValue(variant, out var v)) return v;
            return map.TryGetValue("all", out var all) ? all : null;
        }

        /// <summary>Value for <paramref name="variant"/> only (no "all" fallback) — matches the validator's text_for/card_for.</summary>
        public static string? GetExact(IReadOnlyDictionary<string, string>? map, string variant) =>
            map != null && map.TryGetValue(variant, out var v) ? v : null;
    }

    /// <summary>
    /// A list of ids that is either the same for every variant (JSON array) or keyed per variant
    /// (JSON object {"A": [...], "all": [...]}).
    /// </summary>
    [JsonConverter(typeof(PerVariantListConverter))]
    public sealed class PerVariantList
    {
        public static readonly PerVariantList Empty = new PerVariantList(Array.Empty<string>(), null);

        public IReadOnlyList<string> Shared { get; }
        public IReadOnlyDictionary<string, IReadOnlyList<string>>? ByVariant { get; }

        public PerVariantList(IReadOnlyList<string> shared, IReadOnlyDictionary<string, IReadOnlyList<string>>? byVariant)
        {
            Shared = shared;
            ByVariant = byVariant;
        }

        public IReadOnlyList<string> For(string variant)
        {
            if (ByVariant == null) return Shared;
            if (ByVariant.TryGetValue(variant, out var list)) return list;
            return ByVariant.TryGetValue("all", out var all) ? all : Array.Empty<string>();
        }

        /// <summary>Every id mentioned for any variant.</summary>
        public IEnumerable<string> AllIds() =>
            ByVariant == null ? Shared : ByVariant.Values.SelectMany(l => l).Distinct();
    }

    internal sealed class PerVariantListConverter : JsonConverter<PerVariantList>
    {
        public override PerVariantList ReadJson(JsonReader reader, Type objectType, PerVariantList? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            var token = JToken.Load(reader);
            switch (token.Type)
            {
                case JTokenType.Null: return PerVariantList.Empty;
                case JTokenType.Array:
                    return new PerVariantList(token.Values<string>().Select(s => s ?? "").ToArray(), null);
                case JTokenType.Object:
                    var map = new Dictionary<string, IReadOnlyList<string>>();
                    foreach (var p in ((JObject)token).Properties())
                        map[p.Name] = p.Value.Values<string>().Select(s => s ?? "").ToArray();
                    return new PerVariantList(Array.Empty<string>(), map);
                default:
                    throw new JsonSerializationException($"Invalid id list {token.Type} at {token.Path}");
            }
        }

        public override void WriteJson(JsonWriter writer, PerVariantList? value, JsonSerializer serializer)
        {
            if (value?.ByVariant != null) serializer.Serialize(writer, value.ByVariant);
            else serializer.Serialize(writer, value?.Shared ?? Array.Empty<string>());
        }
    }
}
