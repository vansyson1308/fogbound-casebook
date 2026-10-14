#nullable enable
using System.Linq;
using System.Text.RegularExpressions;

namespace Fogbound.Core
{
    public sealed record SafetyVerdict(bool Safe, string? Reason);

    /// <summary>
    /// Last line of defence on actor replies (GDD §6.4): modern/meta words that break the 1890 fiction, URLs and a
    /// small EN/VI profanity list. Any hit replaces the reply with a scripted fallback line. Words with honest period
    /// uses ("prompt payment", "Dick", "cockney", a "faggot" of wood) are deliberately not listed bare.
    /// </summary>
    public static class SafetyFilter
    {
        private const RegexOptions Ci = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        // Case-sensitive on purpose: "ai" is the Vietnamese for "who".
        private static readonly Regex Ai = new Regex(@"\bA\.?I\b", RegexOptions.CultureInvariant);

        private static readonly Regex Modern = new Regex(
            @"\b(artificial intelligence|language model|llm|chat ?bot|chatgpt|gpt-?\d*|claude|anthropic|openai|(?:system|my|your) prompt|system message|" +
            @"internet|online|website|e-?mail|smart ?phone|computer|software|algorithm|video ?game|as an assistant|" +
            @"trí tuệ nhân tạo|mô hình ngôn ngữ|máy tính|điện thoại thông minh|trò chơi điện tử)\b", Ci);

        private static readonly Regex Url = new Regex(@"(https?://|www\.|\b[a-z0-9-]+\.(com|net|org|io|vn|ai)\b)", Ci);

        private static readonly Regex Profanity = new Regex(
            @"\b(fuck\w*|shit\w*|cunt\w*|bitch\w*|bastard\w*|whore\w*|slut\w*|nigg\w*|retard\w*|" +
            @"địt|đụ|lồn|cặc|buồi|đéo|vãi lồn|đm|dm|vcl|vkl|cl)\b", Ci);

        public static SafetyVerdict Check(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new SafetyVerdict(false, "empty");
            if (Ai.IsMatch(text)) return new SafetyVerdict(false, "modern:AI");
            var m = Modern.Match(text);
            if (m.Success) return new SafetyVerdict(false, "modern:" + m.Value.ToLowerInvariant());
            if (Url.IsMatch(text)) return new SafetyVerdict(false, "url");
            var p = Profanity.Match(text);
            if (p.Success) return new SafetyVerdict(false, "profanity");
            return new SafetyVerdict(true, null);
        }

        public static bool IsSafe(string? text) => Check(text).Safe;

        /// <summary>Clamp to <paramref name="max"/> chars at a word boundary, adding an ellipsis.</summary>
        public static string Clamp(string text, int max)
        {
            if (text.Length <= max) return text;
            var cut = text.Substring(0, max - 1);
            var space = cut.LastIndexOf(' ');
            if (space > max / 2) cut = cut.Substring(0, space);
            return cut.TrimEnd(',', ';', ':', ' ') + "…";
        }

        internal static bool IsKnownMood(string? mood) => new[] { Moods.Neutral, Moods.Nervous, Moods.Angry }.Contains(mood);
    }
}
