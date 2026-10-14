#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    public sealed record IntentMatch(TopicData Topic, double Score, string MatchedAlias);

    /// <summary>
    /// Stage 1 of the dialogue pipeline (Design Bible §2.3): map a typed/spoken line to an unlocked topic without
    /// calling the model. A hit plays the scripted answer. Matching is diacritic-insensitive.
    /// </summary>
    public static class IntentMatcher
    {
        /// <summary>Minimum share of an alias's content words that must appear in the line.</summary>
        public const double TokenOverlapThreshold = 0.6;

        /// <summary>
        /// Best topic for <paramref name="line"/> among <paramref name="candidates"/> (aliases and the chip label), or null.
        /// A whole-phrase alias hit beats a token-overlap hit; longer phrases beat shorter ones.
        /// </summary>
        public static IntentMatch? Match(string line, IEnumerable<TopicData> candidates)
        {
            var normLine = TextNormalizer.Normalize(line);
            if (normLine.Length == 0) return null;
            var lineTokens = new HashSet<string>(normLine.Split(' '));

            IntentMatch? best = null;
            foreach (var topic in candidates)
            {
                foreach (var alias in topic.Aliases.Append(topic.Label))
                {
                    var score = Score(normLine, lineTokens, TextNormalizer.Normalize(alias));
                    if (score > 0 && (best == null || score > best.Score)) best = new IntentMatch(topic, score, alias);
                }
            }
            return best;
        }

        private static double Score(string normLine, HashSet<string> lineTokens, string normAlias)
        {
            if (normAlias.Length == 0) return 0;
            if (TextNormalizer.ContainsPhrase(normLine, normAlias)) return 2 + normAlias.Length / 100.0;

            // Token overlap needs at least two content words: a lone word ("like" in "what was he like") is too weak a
            // signal on its own; single-word aliases still match through whole-phrase containment above.
            var content = normAlias.Split(' ').Where(t => !TextNormalizer.StopWords.Contains(t)).Distinct().ToArray();
            if (content.Length < 2) return 0;
            var overlap = content.Count(lineTokens.Contains) / (double)content.Length;
            return overlap >= TokenOverlapThreshold ? overlap : 0;
        }
    }
}
