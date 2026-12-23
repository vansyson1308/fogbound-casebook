#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>The first ten minutes: Case 1 teaches its rules before they can hurt, and the daily never leaves a gap.</summary>
    public class FirstMysteryTests
    {
        private static CaseData Clockmaker => ContentCases.Get("c01_clockmaker");

        [TestCase("A")]
        [TestCase("B")]
        [TestCase("C")]
        public void Should_FindFirstContradictionInTwoActions_When_FollowingTheTutorial(string variant)
        {
            var c = Clockmaker;
            var plan = SolutionPlanner.Plan(c, variant, new[] { "d_time_faked" });
            Assert.AreEqual(2, plan.Count, "one tap, one link, no question asked");

            // A deduction naming the culprit needs at most three actions more than opening the case.
            var v = c.Variant(variant)!;
            var shortest = c.Deductions.Where(d => d.Variants.Contains(variant) && d.Suspect == v.Culprit)
                .Min(d => SolutionPlanner.Plan(c, variant, new[] { d.Id }).Count);
            Assert.LessOrEqual(shortest, 3);
        }

        [Test]
        public void Should_TeachPatienceTeaPressureAndRescue_When_TutorialRuns()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            var shown = new List<string> { "tb_scene", "tb_talk", "tb_free", "tb_board" };
            var ctx = new TutorialContext(CaseOpened: true, SuspectOpened: true);

            Assert.IsNull(TutorialRules.Next(c, s.State, shown, ctx));
            foreach (var h in new[] { "h_clocks", "h_cup", "h_grate" }) s.Collect(h);
            Assert.IsNull(TutorialRules.Next(c, s.State, shown, ctx), "not on top of the opening beats");
            s.AskTopic("pymm", "t_pymm_alibi");
            Assert.AreEqual("tb_patience", TutorialRules.Next(c, s.State, shown, ctx)?.Id, "the first answer card explains Patience and tea");
            shown.Add("tb_patience");
            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_time_faked" }));
            Assert.AreEqual("tb_pressure", TutorialRules.Next(c, s.State, shown, ctx)?.Id, "the first deduction explains Pressure and Gully");
            shown.Add("tb_pressure");
            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_crane_alibi_false" }));
            Assert.AreEqual("tb_accuse", TutorialRules.Next(c, s.State, shown, ctx)?.Id, "the new beats never block the last one");
            Assert.AreEqual("d_time_faked", c.TutorialBeats.Single(b => b.MilestoneOnDeduction != null).MilestoneOnDeduction);
        }

        [Test]
        public void Should_AlwaysServeAShippedMini_When_OfflineAcrossNewYearAndPastTheSchedule()
        {
            var minis = ContentCases.All.Where(c => c.Daily).Select(c => c.Id).ToArray();
            var seen = new HashSet<string>();
            var last = new DateTime(2026, 10, 25, 23, 59, 59, DateTimeKind.Utc);
            for (var i = 0; i < 800; i++)
            {
                var before = DailyScheduler.Pick(last.AddDays(i), Array.Empty<ScheduleEntry>(), minis);
                var after = DailyScheduler.Pick(last.AddDays(i).AddSeconds(1), Array.Empty<ScheduleEntry>(), minis);
                Assert.AreNotEqual(before.Date, after.Date, "the edition flips exactly at 00:00 UTC");
                Assert.GreaterOrEqual(after.Number, before.Number);
                Assert.IsNotNull(ContentCases.Get(after.MiniId).Variant(after.Variant), after.ToString());
                seen.Add(after.MiniId + after.Variant);
            }
            Assert.AreEqual(minis.Length * 3, seen.Count, "every mini and variant turns up offline");
        }
    }
}
