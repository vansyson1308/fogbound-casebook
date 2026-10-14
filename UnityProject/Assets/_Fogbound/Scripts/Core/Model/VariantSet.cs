#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// The set of variants an item applies to. JSON forms: "all", ["A","B"], true (= all), false (= none).
    /// </summary>
    [JsonConverter(typeof(VariantSetConverter))]
    public sealed class VariantSet : IEquatable<VariantSet>
    {
        public static readonly VariantSet All = new VariantSet(true, Array.Empty<string>());
        public static readonly VariantSet None = new VariantSet(false, Array.Empty<string>());

        public bool IsAll { get; }
        public IReadOnlyList<string> Ids { get; }

        private VariantSet(bool isAll, IReadOnlyList<string> ids)
        {
            IsAll = isAll;
            Ids = ids;
        }

        public static VariantSet Of(IEnumerable<string> ids) => new VariantSet(false, ids.ToArray());

        public bool Contains(string variant) => IsAll || Ids.Contains(variant);

        public bool Equals(VariantSet? other) =>
            other is not null && IsAll == other.IsAll && Ids.SequenceEqual(other.Ids);

        public override bool Equals(object? obj) => Equals(obj as VariantSet);

        public override int GetHashCode() => IsAll ? 1 : Ids.Aggregate(17, (h, s) => h * 31 + s.GetHashCode());

        public override string ToString() => IsAll ? "all" : "[" + string.Join(",", Ids) + "]";
    }

    internal sealed class VariantSetConverter : JsonConverter<VariantSet>
    {
        public override VariantSet ReadJson(JsonReader reader, Type objectType, VariantSet? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            var token = JToken.Load(reader);
            switch (token.Type)
            {
                case JTokenType.Null: return VariantSet.All;
                case JTokenType.Boolean: return token.Value<bool>() ? VariantSet.All : VariantSet.None;
                case JTokenType.String:
                    var s = token.Value<string>();
                    if (s == "all") return VariantSet.All;
                    throw new JsonSerializationException($"Invalid variant set string '{s}' at {token.Path}");
                case JTokenType.Array:
                    return VariantSet.Of(token.Values<string>().Select(v => v ?? ""));
                default:
                    throw new JsonSerializationException($"Invalid variant set {token.Type} at {token.Path}");
            }
        }

        public override void WriteJson(JsonWriter writer, VariantSet? value, JsonSerializer serializer)
        {
            if (value == null || value.IsAll) { writer.WriteValue("all"); return; }
            serializer.Serialize(writer, value.Ids);
        }
    }
}
