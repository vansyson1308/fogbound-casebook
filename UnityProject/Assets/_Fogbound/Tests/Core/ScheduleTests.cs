#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>
    /// The published Morning Edition schedule (tools/make_schedule.py → content/schedule/daily_schedule.json, pasted into
    /// Remote Config daily_schedule) parses with the game's own parser and keeps the LiveOps rules.
    /// </summary>
    public class ScheduleTests
    {
        private static string SchedulePath => Path.Combine(TestContent.RepoRoot, "content", "schedule", "daily_schedule.json");

        private static IReadOnlyList<string> MiniIds() =>
            Directory.GetFiles(Path.Combine(TestContent.RepoRoot, "content", "minis"), "*.json")
                .Select(f => CaseLoader.FromJson(File.ReadAllText(f))).Where(c => c.Daily).Select(c => c.Id).ToArray();

        [Test]
        public void Should_CoverNinetyConsecutiveDays_When_ScheduleGenerated()
        {
            var s = DailyScheduler.ParseSchedule(File.ReadAllText(SchedulePath));
            Assert.AreEqual(90, s.Count);
            for (var i = 1; i < s.Count; i++)
                Assert.AreEqual(1, (DailyScheduler.ParseDateKey(s[i].Date) - DailyScheduler.ParseDateKey(s[i - 1].Date)).TotalDays, s[i].Date);
        }

        [Test]
        public void Should_UseShippedMinisWithoutRepeats_When_ScheduleGenerated()
        {
            var s = DailyScheduler.ParseSchedule(File.ReadAllText(SchedulePath));
            var minis = MiniIds();
            var miniGap = System.Math.Min(30, minis.Count) - 1;
            for (var i = 0; i < s.Count; i++)
            {
                CollectionAssert.Contains(minis, s[i].MiniId);
                CollectionAssert.Contains(DailyScheduler.Variants.ToArray(), s[i].Variant);
                for (var j = System.Math.Max(0, i - 29); j < i; j++)
                    Assert.IsFalse(s[j].MiniId == s[i].MiniId && s[j].Variant == s[i].Variant, $"{s[i].Date}: pair repeats within 30 days");
                for (var j = System.Math.Max(0, i - miniGap + 1); j < i; j++)
                    Assert.AreNotEqual(s[j].MiniId, s[i].MiniId, $"{s[i].Date}: mini repeats within {miniGap} days");
            }
        }

        [Test]
        public void Should_FollowSchedule_When_PickingTodaysEdition()
        {
            var s = DailyScheduler.ParseSchedule(File.ReadAllText(SchedulePath));
            var day = s[10];
            var pick = DailyScheduler.Pick(DailyScheduler.ParseDateKey(day.Date).AddHours(9), s, MiniIds());
            Assert.AreEqual((day.MiniId, day.Variant, true), (pick.MiniId, pick.Variant, pick.Scheduled));
        }
    }
}
