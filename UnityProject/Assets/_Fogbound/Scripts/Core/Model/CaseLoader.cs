#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Fogbound.Core
{
    public sealed class CaseLoadException : Exception
    {
        public CaseLoadException(string message, Exception? inner = null) : base(message, inner) { }
    }

    public static class CaseLoader
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
        };

        /// <summary>Parses a case (or mini) JSON. Unknown fields are ignored. Throws <see cref="CaseLoadException"/> on malformed input.</summary>
        public static CaseData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new CaseLoadException("Case JSON is empty.");
            CaseData? data;
            try
            {
                data = JsonConvert.DeserializeObject<CaseData>(json, Settings);
            }
            catch (JsonException e)
            {
                throw new CaseLoadException($"Case JSON is malformed: {e.Message}", e);
            }
            if (data == null) throw new CaseLoadException("Case JSON is null.");
            if (string.IsNullOrEmpty(data.Id)) throw new CaseLoadException("Case JSON has no id.");
            if (data.Variants.Count == 0) throw new CaseLoadException($"Case {data.Id} has no variants.");

            return data with
            {
                Suspects = data.Suspects
                    .Select(s => s with { CoverStoryForModel = StripAuthorMarks(s.CoverStoryAuthor) })
                    .ToArray(),
            };
        }

        public static IReadOnlyDictionary<string, string> StripAuthorMarks(IReadOnlyDictionary<string, string> coverStory) =>
            coverStory.ToDictionary(kv => kv.Key, kv => StripAuthorMarks(kv.Value));

        /// <summary>
        /// Removes the author-only "TRUE:" / "LIE:" prefix and everything from "(In truth" onwards.
        /// The culprit's true account must never reach the model (GDD §6.1).
        /// </summary>
        public static string StripAuthorMarks(string text)
        {
            var s = text.TrimStart();
            foreach (var prefix in new[] { "TRUE:", "LIE:" })
            {
                if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(prefix.Length);
                    break;
                }
            }
            var truth = s.IndexOf("(In truth", StringComparison.OrdinalIgnoreCase);
            if (truth >= 0) s = s.Substring(0, truth);
            return s.Trim();
        }
    }
}
