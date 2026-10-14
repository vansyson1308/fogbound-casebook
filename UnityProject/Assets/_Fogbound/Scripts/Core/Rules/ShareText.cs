#nullable enable
using System;
using System.Globalization;
using System.Text;

namespace Fogbound.Core
{
    /// <summary>
    /// Spoiler-free share text (Design Bible §2.6): numbers and emoji only, never names or clues.
    /// Localised words (case title, rank name) are passed in by the caller.
    /// </summary>
    public static class ShareText
    {
        public const int GridWidth = 5;

        /// <summary>Story case: "🕯️ Fogbound Casebook · {title}\n⚖️✅ Inspector 86 · 🗨 14/22 💡1".</summary>
        public static string Story(string caseTitle, string rankName, int score, bool solved, int questions, int par, int hints)
        {
            var sb = new StringBuilder();
            sb.Append("🕯️ Fogbound Casebook · ").Append(caseTitle).Append('\n');
            sb.Append(solved ? "⚖️✅ " : "⚖️❌ ").Append(rankName).Append(' ').Append(score.ToString(CultureInfo.InvariantCulture));
            sb.Append(" · 🗨 ").Append(questions).Append('/').Append(par);
            if (hints > 0) sb.Append(' ').Append(Repeat("💡", hints));
            return sb.ToString();
        }

        /// <summary>
        /// Morning Edition grid: header, clues row (🔎/⬜), deductions row (🧩/⬜), verdict row (✅/❌), 💡 per hint.
        /// </summary>
        public static string Daily(int number, TimeSpan time, int streak, int cluesFound, int cluesTotal,
            int deductionsMade, int deductionsTotal, bool correct, int hints)
        {
            var sb = new StringBuilder();
            sb.Append("🕯️ Fogbound #").Append(number.ToString("000", CultureInfo.InvariantCulture))
              .Append(" · ").Append((int)time.TotalMinutes).Append(':').Append(time.Seconds.ToString("00", CultureInfo.InvariantCulture))
              .Append(" · 🔥").Append(streak).Append('\n');
            sb.Append(Bar("🔎", cluesFound, cluesTotal)).Append('\n');
            sb.Append(Bar("🧩", deductionsMade, deductionsTotal)).Append('\n');
            sb.Append(correct ? "⚖️✅" : "⚖️❌");
            if (hints > 0) sb.Append(Repeat("💡", hints));
            return sb.ToString();
        }

        private static string Bar(string mark, int done, int total)
        {
            total = Math.Max(0, total);
            done = Math.Max(0, Math.Min(done, total));
            return Repeat(mark, done) + Repeat("⬜", total - done);
        }

        private static string Repeat(string s, int n)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < n; i++) sb.Append(s);
            return sb.ToString();
        }
    }
}
