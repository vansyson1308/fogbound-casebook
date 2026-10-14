#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class ScoringTests
    {
        [Test]
        public void Should_Score100_When_PerfectUnderPar()
        {
            var s = Scoring.Score(true, true, true, 2, questions: 20, par: 22, hints: 0, rescues: 0, failedAttempts: 0, unsolved: false);
            Assert.AreEqual(100, s.Total);
            Assert.AreEqual(Ranks.Master, s.Rank);
        }

        [Test]
        public void Should_ApplyEveryPenalty_When_PlayerStruggles()
        {
            var s = Scoring.Score(true, true, true, 2, questions: 27, par: 22, hints: 1, rescues: 1, failedAttempts: 1, unsolved: false);
            Assert.AreEqual(10, s.OverParPenalty);
            Assert.AreEqual(5, s.HintPenalty);
            Assert.AreEqual(10, s.RescuePenalty);
            Assert.AreEqual(15, s.AttemptPenalty);
            Assert.AreEqual(60, s.Total);
            Assert.AreEqual(Ranks.Sergeant, s.Rank);
        }

        [Test]
        public void Should_NeverGoNegativeOrAboveCap_When_Unsolved()
        {
            Assert.AreEqual(0, Scoring.Score(false, false, false, 0, 99, 22, 9, 3, 2, unsolved: true).Total);
            var s = Scoring.Score(true, false, true, 2, 10, 22, 0, 0, 2, unsolved: true);
            Assert.AreEqual(Scoring.UnsolvedCap, s.Total);
            Assert.IsTrue(s.Capped);
        }

        [TestCase(95, Ranks.Master)]
        [TestCase(94, Ranks.Inspector)]
        [TestCase(80, Ranks.Inspector)]
        [TestCase(79, Ranks.Sergeant)]
        [TestCase(60, Ranks.Sergeant)]
        [TestCase(59, Ranks.Constable)]
        [TestCase(0, Ranks.Constable)]
        public void Should_MapThresholds_When_Ranking(int score, string rank)
        {
            Assert.AreEqual(rank, Scoring.Rank(score));
        }

        [Test]
        public void Should_ShowNumbersOnly_When_SharingStoryCase()
        {
            var text = ShareText.Story("The Clockmaker's Last Hour", "Inspector", 86, true, 14, 22, 1);
            Assert.AreEqual("🕯️ Fogbound Casebook · The Clockmaker's Last Hour\n⚖️✅ Inspector 86 · 🗨 14/22 💡", text);
        }

        [Test]
        public void Should_DrawWordleGrid_When_SharingDaily()
        {
            var text = ShareText.Daily(14, new TimeSpan(0, 4, 52), 7, 4, 5, 2, 3, true, 0);
            Assert.AreEqual("🕯️ Fogbound #014 · 4:52 · 🔥7\n🔎🔎🔎🔎⬜\n🧩🧩⬜\n⚖️✅", text);
            StringAssert.EndsWith("⚖️❌💡💡", ShareText.Daily(1, TimeSpan.Zero, 0, 0, 1, 0, 1, false, 2));
        }
    }

    public class TutorialRulesTests
    {
        private static CaseData Clockmaker => TestContent.LoadCase("c01_clockmaker");

        [Test]
        public void Should_ShowBeatsInOrder_When_ConditionsHold()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            var shown = new List<string>();
            var ctx = new TutorialContext(CaseOpened: true, SuspectOpened: false);

            Assert.AreEqual("tb_scene", TutorialRules.Next(c, s.State, shown, ctx)!.Id);
            shown.Add("tb_scene");
            Assert.IsNull(TutorialRules.Next(c, s.State, shown, ctx), "reports don't count as found cards");

            s.Collect("h_clocks");
            s.Collect("h_cup");
            s.Collect("h_grate");
            Assert.AreEqual("tb_talk", TutorialRules.Next(c, s.State, shown, ctx)!.Id);
            shown.Add("tb_talk");
            Assert.AreEqual("tb_board", TutorialRules.Next(c, s.State, shown, ctx)!.Id, "has:f_clocks_stopped,f_tod_window");
            shown.Add("tb_board");
            Assert.AreEqual("tb_free", TutorialRules.Next(c, s.State, shown, ctx with { SuspectOpened = true })!.Id);
        }

        [Test]
        public void Should_FinishBeat_When_PlayerFollowsIt()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            var ctx = new TutorialContext(true, false);
            TutorialBeat Beat(string id) => c.TutorialBeats.First(b => b.Id == id);

            Assert.IsFalse(TutorialRules.Done(c, s.State, Beat("tb_scene"), ctx));
            s.Collect("h_clocks");
            Assert.IsTrue(TutorialRules.Done(c, s.State, Beat("tb_scene"), ctx), "any hotspot tapped");

            Assert.IsFalse(TutorialRules.Done(c, s.State, Beat("tb_talk"), ctx));
            Assert.IsTrue(TutorialRules.Done(c, s.State, Beat("tb_talk"), ctx with { SuspectOpened = true }), "suspect opened");

            Assert.IsFalse(TutorialRules.Done(c, s.State, Beat("tb_board"), ctx));
            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_time_faked" }));
            Assert.IsTrue(TutorialRules.Done(c, s.State, Beat("tb_board"), ctx), "milestone deduction made");
            Assert.IsFalse(TutorialRules.Done(c, s.State, Beat("tb_accuse"), ctx), "accuse stays until the case ends");
        }

        [Test]
        public void Should_SkipBeat_When_AlreadyFollowed()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            s.Collect("h_clocks");
            s.Collect("h_cup");
            s.Collect("h_grate");
            var next = TutorialRules.Next(c, s.State, new List<string>(), new TutorialContext(true, true));
            Assert.AreNotEqual("tb_scene", next?.Id, "hotspot already tapped");
            Assert.AreNotEqual("tb_talk", next?.Id, "suspect already opened");
        }

        [TestCase("tb_scene", TutorialZone.Scene)]
        [TestCase("tb_talk", TutorialZone.Suspects)]
        [TestCase("tb_board", TutorialZone.Anywhere)]
        [TestCase("tb_accuse", TutorialZone.Anywhere)]
        public void Should_MapBeatToZone_When_PointingAtTarget(string beat, TutorialZone zone)
        {
            var c = Clockmaker;
            Assert.AreEqual(zone, TutorialRules.Zone(c, c.TutorialBeats.First(b => b.Id == beat)));
        }

        [Test]
        public void Should_DetectCulpritDeduction_When_Made()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            Assert.IsFalse(TutorialRules.Holds(c, s.State, "any_culprit_deduction", new TutorialContext(true, true)));
            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_crane_alibi_false" }));
            Assert.IsTrue(TutorialRules.Holds(c, s.State, "any_culprit_deduction", new TutorialContext(true, true)));
            Assert.IsFalse(TutorialRules.Holds(c, s.State, "unknown_condition", new TutorialContext(true, true)));
        }
    }
}
