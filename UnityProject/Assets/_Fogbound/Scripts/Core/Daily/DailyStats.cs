#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>Wordle-style stats for the Morning Edition (Design Bible §2.6).</summary>
    public sealed record DailySummary(int Played, int Won, int WinPercent, int Streak, int MaxStreak, IReadOnlyList<int> Distribution)
    {
        public static readonly string[] BucketLabels = { "≤8", "9–10", "11–12", "13–15", "16+" };
    }

    /// <summary>
    /// Records results and derives streaks from the history alone (nothing derived is stored, so stats can never drift).
    /// A streak counts consecutive UTC days with a correct accusation. It is still alive when the last solve was
    /// yesterday (UTC) — today simply hasn't been played yet. DECISION: no other timezone grace: UTC only, everywhere.
    /// </summary>
    public static class DailyStats
    {
        /// <summary>One attempt per day: the first result for a date is kept, later ones are ignored.</summary>
        public static DailyProgress Record(DailyProgress progress, string dateKey, DailyResult result)
        {
            if (progress.History.ContainsKey(dateKey)) return progress;
            var history = new Dictionary<string, DailyResult>(progress.History) { [dateKey] = result };
            var next = progress with { History = history, LastDate = dateKey };
            return next with { Streak = Summarise(next, dateKey).Streak };
        }

        public static bool Played(DailyProgress progress, string dateKey) => progress.History.ContainsKey(dateKey);

        public static DailySummary Summarise(DailyProgress progress, string todayKey)
        {
            var results = progress.History;
            var played = results.Count;
            var won = results.Values.Count(r => r.Solved);
            var solvedDays = results.Where(kv => kv.Value.Solved).Select(kv => DailyScheduler.ParseDateKey(kv.Key).Date).ToHashSet();

            var today = DailyScheduler.ParseDateKey(todayKey).Date;
            var start = solvedDays.Contains(today) ? today : today.AddDays(-1);
            var streak = 0;
            for (var d = start; solvedDays.Contains(d); d = d.AddDays(-1)) streak++;

            var max = 0;
            foreach (var d in solvedDays)
            {
                if (solvedDays.Contains(d.AddDays(-1))) continue; // not a run start
                var run = 0;
                for (var x = d; solvedDays.Contains(x); x = x.AddDays(1)) run++;
                max = Math.Max(max, run);
            }

            var buckets = new int[DailySummary.BucketLabels.Length];
            foreach (var r in results.Values.Where(r => r.Solved)) buckets[Bucket(r.Q)]++;
            var pct = played == 0 ? 0 : (int)Math.Round(100.0 * won / played);
            return new DailySummary(played, won, pct, streak, max, buckets);
        }

        public static int Bucket(int questions) =>
            questions <= 8 ? 0 : questions <= 10 ? 1 : questions <= 12 ? 2 : questions <= 15 ? 3 : 4;
    }
}
