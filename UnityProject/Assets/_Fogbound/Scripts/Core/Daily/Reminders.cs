#nullable enable
using System;
using System.Collections.Generic;

namespace Fogbound.Core
{
    /// <summary>A local notification to schedule: stable id, local fire time, "ui" string key for its text.</summary>
    public sealed record Reminder(string Id, DateTime Local, string TextKey);

    /// <summary>
    /// Local, opt-in reminders (GDD §13.2): "The Morning Edition is out" at the player's hour, and a streak-at-risk
    /// nudge at 20:00 local when a live streak hasn't been extended today. Re-planned on every app open and after a solve.
    /// </summary>
    public static class Reminders
    {
        public const string EditionOut = "me_out";
        public const string StreakAtRisk = "me_streak";
        public const int StreakHour = 20;

        public static readonly IReadOnlyList<string> Ids = new[] { EditionOut, StreakAtRisk };

        public static IReadOnlyList<Reminder> Plan(DateTime nowLocal, NotifyPrefs prefs, bool playedToday, int streak)
        {
            var list = new List<Reminder>();
            if (!prefs.Enabled) return list;
            var hour = Math.Max(0, Math.Min(23, prefs.Hour));
            var out_ = nowLocal.Date.AddHours(hour);
            if (out_ <= nowLocal) out_ = out_.AddDays(1);
            list.Add(new Reminder(EditionOut, out_, "ui.notify.out"));

            var risk = nowLocal.Date.AddHours(StreakHour);
            if (streak > 0 && !playedToday && nowLocal < risk) list.Add(new Reminder(StreakAtRisk, risk, "ui.notify.streak"));
            return list;
        }
    }
}
