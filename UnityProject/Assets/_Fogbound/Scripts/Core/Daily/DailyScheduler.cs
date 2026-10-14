#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fogbound.Core
{
    /// <summary>One scheduled Morning Edition (Remote Config <c>daily_schedule</c> entry).</summary>
    public sealed record ScheduleEntry(string Date, string MiniId, string Variant);

    /// <summary>Today's mini for everyone: same mini, same variant, edition number.</summary>
    public sealed record DailyPick(string Date, int Number, string MiniId, string Variant, bool Scheduled);

    /// <summary>
    /// (UTC date) → (mini, variant). The LiveOps schedule wins when it names a mini that ships in this build; otherwise
    /// a deterministic hash of the date picks one, so the daily works offline and every player gets the same case.
    /// Days are UTC days only: the edition flips at 00:00 UTC everywhere (Design Bible §2.6).
    /// </summary>
    public static class DailyScheduler
    {
        // DECISION: Morning Edition #1 is 2026-11-01 UTC (planned soft launch); earlier dates clamp to #1.
        public static readonly DateTime Epoch = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        public static readonly IReadOnlyList<string> Variants = new[] { "A", "B", "C" };

        public static string DateKey(DateTime utc) => utc.ToUniversalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public static DateTime ParseDateKey(string key) =>
            DateTime.ParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

        public static int EditionNumber(DateTime utc) => Math.Max(1, (int)(utc.ToUniversalTime().Date - Epoch).TotalDays + 1);

        /// <summary>Leaderboard bucket for the day: <c>me_yyyyMMdd</c>.</summary>
        public static string LeaderboardId(string dateKey) => "me_" + dateKey.Replace("-", "");

        public static DailyPick Pick(DateTime utcNow, IReadOnlyList<ScheduleEntry> schedule, IReadOnlyList<string> miniIds)
        {
            if (miniIds.Count == 0) throw new ArgumentException("No minis ship in this build.", nameof(miniIds));
            var key = DateKey(utcNow);
            var number = EditionNumber(utcNow);
            var entry = schedule.LastOrDefault(e => e.Date == key && miniIds.Contains(e.MiniId) && Variants.Contains(e.Variant));
            if (entry != null) return new DailyPick(key, number, entry.MiniId, entry.Variant, true);

            var sorted = miniIds.OrderBy(id => id, StringComparer.Ordinal).ToArray();
            var h = Fnv1a(key);
            var mini = sorted[(int)(h % (uint)sorted.Length)];
            var variant = Variants[(int)((h / (uint)sorted.Length) % (uint)Variants.Count)];
            return new DailyPick(key, number, mini, variant, false);
        }

        /// <summary>Parses the Remote Config JSON array; malformed entries are skipped, malformed JSON yields an empty schedule.</summary>
        public static IReadOnlyList<ScheduleEntry> ParseSchedule(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Array.Empty<ScheduleEntry>();
            try
            {
                return JArray.Parse(json!)
                    .OfType<JObject>()
                    .Select(o => new ScheduleEntry((string?)o["date"] ?? "", (string?)o["miniId"] ?? "", (string?)o["variant"] ?? ""))
                    .Where(e => e.Date.Length == 10 && e.MiniId.Length > 0 && e.Variant.Length > 0)
                    .ToArray();
            }
            catch (JsonException)
            {
                return Array.Empty<ScheduleEntry>();
            }
        }

        /// <summary>FNV-1a 32-bit: stable across runtimes (string.GetHashCode is randomised per process).</summary>
        public static uint Fnv1a(string s)
        {
            var h = 2166136261u;
            foreach (var c in s)
            {
                h ^= c;
                h *= 16777619u;
            }
            return h;
        }
    }
}
