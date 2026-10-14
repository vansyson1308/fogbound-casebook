#nullable enable
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class CardDetailsTests
    {
        private static CaseData Clockmaker => TestContent.LoadCase("c01_clockmaker");

        [Test]
        public void Should_DescribeSceneSource_When_EvidenceCard()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            s.Collect("h_clocks");
            var d = CardDetails.For(c, s.State, "f_clocks_stopped")!;
            Assert.AreEqual(CardSource.Scene, d.Source);
            Assert.AreEqual(c.Scenes.First(sc => sc.Hotspots.Any(h => h.Id == "h_clocks")).Id, d.SceneId);
            Assert.IsEmpty(d.MadeDeductions, "no deduction made yet");
            Assert.IsTrue(d.Presentable);
        }

        [Test]
        public void Should_ListOnlyMadeDeductions_When_CardIsLinked()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            Assert.AreEqual(CardSource.Report, CardDetails.For(c, s.State, "f_tod_window")!.Source);
            Assert.IsEmpty(CardDetails.For(c, s.State, "f_tod_window")!.MadeDeductions, "unmade deductions are never hinted");

            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_time_faked" }));
            CollectionAssert.Contains(CardDetails.For(c, s.State, "f_tod_window")!.MadeDeductions, "d_time_faked");
            var deduction = CardDetails.For(c, s.State, "d_time_faked")!;
            Assert.AreEqual(CardSource.Deduction, deduction.Source);
            CollectionAssert.AreEquivalent(new[] { "f_clocks_stopped", "f_tod_window" }, deduction.Pair);
        }

        [Test]
        public void Should_NameSpeaker_When_TestimonyCard()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            foreach (var topic in c.Topics.Where(t => t.Suspect == "pymm")) s.AskTopic("pymm", topic.Id);
            var testimony = s.State.Cards.Select(id => CardDetails.For(c, s.State, id)!).First(d => d.Card.Type == CardTypes.Testimony);
            Assert.AreEqual(CardSource.Suspect, testimony.Source);
            Assert.IsNotNull(testimony.Suspect);
        }

        [Test]
        public void Should_ReturnNull_When_CardUnknown()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            Assert.IsNull(CardDetails.For(c, s.State, "f_clocks_stopped"), "not found yet");
            Assert.IsNull(CardDetails.For(c, s.State, "nope"));
        }
    }
}
