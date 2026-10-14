#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Fogbound.Core
{
    /// <summary>
    /// Lower-case, punctuation-free, diacritic-free text for matching ("Tối qua ông ở đâu?" → "toi qua ong o dau").
    /// Vietnamese players often type without tone marks, so matching ignores them.
    /// </summary>
    public static class TextNormalizer
    {
        public static string Normalize(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var decomposed = text!.ToLowerInvariant().Replace('đ', 'd').Replace('Đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var ch in decomposed)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark || cat == UnicodeCategory.SpacingCombiningMark || cat == UnicodeCategory.EnclosingMark) continue;
                sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            }
            return string.Join(" ", sb.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        public static IReadOnlyList<string> Tokens(string? text) =>
            Normalize(text).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Whole-word containment of a normalised phrase in a normalised line.</summary>
        public static bool ContainsPhrase(string normalizedLine, string normalizedPhrase) =>
            normalizedPhrase.Length > 0 && (" " + normalizedLine + " ").Contains(" " + normalizedPhrase + " ");

        /// <summary>Function words that carry no topic (EN + diacritic-free VI). Kept short on purpose.</summary>
        public static readonly HashSet<string> StopWords = new HashSet<string>(new[]
        {
            "a", "an", "the", "you", "your", "i", "me", "my", "we", "he", "she", "it", "his", "her", "him", "they", "them",
            "is", "are", "was", "were", "be", "been", "do", "did", "does", "have", "has", "had", "to", "of", "in", "on",
            "at", "for", "about", "and", "or", "what", "where", "when", "why", "how", "who", "that", "this", "with",
            "tell", "me", "please", "mr", "mrs", "miss", "sir", "madam",
            "ong", "ba", "co", "anh", "chi", "toi", "la", "cua", "va", "thi", "da", "co", "khong", "gi", "nao", "ve", "cho",
        });
    }
}
