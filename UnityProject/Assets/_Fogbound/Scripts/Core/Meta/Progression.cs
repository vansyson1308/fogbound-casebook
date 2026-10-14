#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>Detective title from total XP (GDD §12): Constable → Sergeant → Inspector → Chief Inspector → Master Sleuth.</summary>
    public sealed record Title(string Id, int MinXp);

    /// <summary>
    /// XP, titles and Shillings (GDD §12). Rewards are granted once per (case, variant) and once per daily date, so a
    /// replayed or reopened solve can't farm currency.
    /// </summary>
    public static class Progression
    {
        public const string ChiefInspector = "chief";

        // DECISION: thresholds sized for Chapter 1 (3 cases × 3 variants ≈ 2 400 XP + dailies): Inspector after the
        // chapter's first pass, Master Sleuth after every variant plus a few weeks of dailies.
        public static readonly IReadOnlyList<Title> Titles = new[]
        {
            new Title(Ranks.Constable, 0),
            new Title(Ranks.Sergeant, 250),
            new Title(Ranks.Inspector, 700),
            new Title(ChiefInspector, 1500),
            new Title(Ranks.Master, 3000),
        };

        public const int DailyShillings = 5;
        public const int DailyXpBase = 20;

        public static Title TitleFor(int xp) => Titles.Last(t => xp >= t.MinXp);

        /// <summary>Next title and the XP still needed, or null at Master Sleuth.</summary>
        public static (Title next, int remaining)? NextTitle(int xp)
        {
            var next = Titles.FirstOrDefault(t => t.MinXp > xp);
            return next == null ? null : (next, next.MinXp - xp);
        }

        public static int CaseXp(int score) => Math.Max(0, score);
        public static int CaseShillings(int score) => Math.Max(0, score) / 10;
        public static int DailyXp(int score, bool solved) => solved ? DailyXpBase + Math.Max(0, score) / 2 : DailyXpBase / 2;

        /// <summary>Story solve: XP + score/10 Shillings, once per (case, variant).</summary>
        public static SaveData RewardCase(SaveData save, string caseId, string variant, int score, bool solved)
        {
            var key = caseId + ":" + variant;
            if (!solved || save.Rewarded.Contains(key)) return save;
            return save with
            {
                Rewarded = save.Rewarded.Append(key).ToArray(),
                Xp = save.Xp + CaseXp(score),
                Shillings = save.Shillings + CaseShillings(score),
            };
        }

        /// <summary>Daily: records the result (first attempt only) and grants XP + 5 Shillings for a solve.</summary>
        public static SaveData RewardDaily(SaveData save, string dateKey, DailyResult result)
        {
            if (DailyStats.Played(save.Daily, dateKey)) return save;
            return save with
            {
                Daily = DailyStats.Record(save.Daily, dateKey, result),
                Xp = save.Xp + DailyXp(result.Score, result.Solved),
                Shillings = save.Shillings + (result.Solved ? DailyShillings : 0),
            };
        }
    }
}
