#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class DailyTests
    {
        private static readonly string[] Minis = { "m02_b", "m01_a", "m03_c" };

        private static DateTime Utc(int y, int m, int d, int h = 12) => new DateTime(y, m, d, h, 0, 0, DateTimeKind.Utc);

        [Test]
        public void Should_UseSchedule_When_DateIsScheduledWithShippedMini()
        {
            var schedule = new[] { new ScheduleEntry("2026-11-05", "m03_c", "B") };
            var pick = DailyScheduler.Pick(Utc(2026, 11, 5), schedule, Minis);
            Assert.AreEqual(("m03_c", "B", true), (pick.MiniId, pick.Variant, pick.Scheduled));
            Assert.AreEqual(5, pick.Number);
        }

        [Test]
        public void Should_FallBackToHash_When_ScheduleNamesUnknownMini()
        {
            var schedule = new[] { new ScheduleEntry("2026-11-05", "m99_missing", "B") };
            var pick = DailyScheduler.Pick(Utc(2026, 11, 5), schedule, Minis);
            Assert.IsFalse(pick.Scheduled);
            CollectionAssert.Contains(Minis, pick.MiniId);
            CollectionAssert.Contains(DailyScheduler.Variants.ToArray(), pick.Variant);
        }

        [Test]
        public void Should_PickSameMiniForEveryone_When_SameUtcDay()
        {
            var early = DailyScheduler.Pick(Utc(2026, 12, 1, 0), Array.Empty<ScheduleEntry>(), Minis);
            var late = DailyScheduler.Pick(Utc(2026, 12, 1, 23), Array.Empty<ScheduleEntry>(), Minis.Reverse().ToArray());
            Assert.AreEqual(early, late, "order of the mini list and hour of day do not matter");
            var spread = Enumerable.Range(0, 60).Select(i => DailyScheduler.Pick(Utc(2026, 11, 1).AddDays(i), Array.Empty<ScheduleEntry>(), Minis))
                .Select(p => p.MiniId + p.Variant).Distinct().Count();
            Assert.Greater(spread, 5, "the fallback varies day to day");
        }

        [Test]
        public void Should_FlipEditionAtUtcMidnight_When_LocalTimeDiffers()
        {
            var beforeMidnightUtc = new DateTimeOffset(2026, 11, 10, 23, 59, 0, TimeSpan.Zero).UtcDateTime;
            var afterInHanoi = new DateTimeOffset(2026, 11, 11, 6, 59, 0, TimeSpan.FromHours(7)).UtcDateTime; // 23:59 UTC
            Assert.AreEqual(DailyScheduler.DateKey(beforeMidnightUtc), DailyScheduler.DateKey(afterInHanoi));
            Assert.AreEqual("2026-11-10", DailyScheduler.DateKey(afterInHanoi));
        }

        [Test]
        public void Should_IgnoreBadEntries_When_ParsingSchedule()
        {
            var s = DailyScheduler.ParseSchedule("[{\"date\":\"2026-11-02\",\"miniId\":\"m01_a\",\"variant\":\"C\"},{\"date\":\"bad\"},42]");
            Assert.AreEqual(1, s.Count);
            Assert.AreEqual(0, DailyScheduler.ParseSchedule("{not json").Count);
            Assert.AreEqual(0, DailyScheduler.ParseSchedule(null).Count);
        }

        [Test]
        public void Should_NameLeaderboardBucketByDate_When_Submitting()
        {
            Assert.AreEqual("me_20261107", DailyScheduler.LeaderboardId("2026-11-07"));
        }

        [Test]
        public void Should_RankScoreThenFewerQuestionsThenFaster_When_Packed()
        {
            var a = DailyLeaderboard.Pack(90, 9, 300);
            Assert.Greater(DailyLeaderboard.Pack(95, 20, 900), a, "score first");
            Assert.Greater(DailyLeaderboard.Pack(90, 8, 900), a, "then fewer questions");
            Assert.Greater(DailyLeaderboard.Pack(90, 9, 299), a, "then faster");
            Assert.AreEqual((90, 9, 300), DailyLeaderboard.Unpack(a));
            Assert.AreEqual((100, 0, 0), DailyLeaderboard.Unpack(DailyLeaderboard.Pack(120, -3, -1)), "clamped");
        }

        [Test]
        public void Should_KeepFirstAttemptOnly_When_RecordingTwice()
        {
            var p = DailyStats.Record(new DailyProgress(), "2026-11-02", new DailyResult { Solved = true, Q = 9, Score = 90 });
            p = DailyStats.Record(p, "2026-11-02", new DailyResult { Solved = false, Q = 3 });
            Assert.IsTrue(p.History["2026-11-02"].Solved);
            Assert.AreEqual(1, p.History.Count);
        }

        [Test]
        public void Should_CountStreakAcrossUtcDays_When_SolvedConsecutively()
        {
            var p = new DailyProgress();
            foreach (var d in new[] { "2026-11-01", "2026-11-02", "2026-11-03", "2026-11-05", "2026-11-06" })
                p = DailyStats.Record(p, d, new DailyResult { Solved = true, Q = 10 });
            p = DailyStats.Record(p, "2026-11-04", new DailyResult { Solved = false, Q = 14 });

            var today = DailyStats.Summarise(p, "2026-11-06");
            Assert.AreEqual(2, today.Streak);
            Assert.AreEqual(3, today.MaxStreak);
            Assert.AreEqual(6, today.Played);
            Assert.AreEqual(83, today.WinPercent);
            Assert.AreEqual(5, today.Distribution[DailyStats.Bucket(10)]);

            Assert.AreEqual(2, DailyStats.Summarise(p, "2026-11-07").Streak, "alive until today's edition is played");
            Assert.AreEqual(0, DailyStats.Summarise(p, "2026-11-08").Streak, "a missed UTC day breaks it");
        }

        [Test]
        public void Should_PlanEditionAndStreakReminders_When_OptedIn()
        {
            var prefs = new NotifyPrefs { Enabled = true, Hour = 8 };
            var morning = Reminders.Plan(new DateTime(2026, 11, 3, 7, 0, 0), prefs, playedToday: false, streak: 3);
            Assert.AreEqual(new DateTime(2026, 11, 3, 8, 0, 0), morning[0].Local);
            Assert.AreEqual(new DateTime(2026, 11, 3, 20, 0, 0), morning[1].Local);

            var evening = Reminders.Plan(new DateTime(2026, 11, 3, 21, 0, 0), prefs, playedToday: false, streak: 3);
            Assert.AreEqual(1, evening.Count, "too late for today's streak nudge");
            Assert.AreEqual(new DateTime(2026, 11, 4, 8, 0, 0), evening[0].Local);

            Assert.AreEqual(1, Reminders.Plan(new DateTime(2026, 11, 3, 9, 0, 0), prefs, playedToday: true, streak: 3).Count);
            Assert.AreEqual(1, Reminders.Plan(new DateTime(2026, 11, 3, 9, 0, 0), prefs, playedToday: false, streak: 0).Count);
            Assert.IsEmpty(Reminders.Plan(DateTime.Now, new NotifyPrefs { Enabled = false }, false, 5));
        }

        [Test]
        public void Should_ProduceSpoilerFreeGrid_When_Sharing()
        {
            var text = ShareText.Daily(14, TimeSpan.FromSeconds(292), 7, 4, 5, 2, 3, true, 1);
            StringAssert.Contains("#014 · 4:52 · 🔥7", text);
            StringAssert.Contains("🔎🔎🔎🔎⬜", text);
            StringAssert.Contains("🧩🧩⬜", text);
            StringAssert.Contains("⚖️✅💡", text);
            Assert.LessOrEqual(text.Split('\n').Length, 6);
        }
    }
}
