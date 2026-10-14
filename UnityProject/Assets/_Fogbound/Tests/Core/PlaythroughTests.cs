#nullable enable
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>Every variant of Case 1 is solvable with chips, presented cards and the Board alone (Non-negotiable #2).</summary>
    public class PlaythroughTests
    {
        private static CaseData Clockmaker => TestContent.LoadCase("c01_clockmaker");

        [TestCase("A")]
        [TestCase("B")]
        [TestCase("C")]
        public void Should_SolveWithChipsOnly_When_FollowingThePlan(string variant)
        {
            var c = Clockmaker;
            var session = CaseSession.Start(c, variant);
            var v = c.Variant(variant)!;

            Play.Execute(session, SolutionPlanner.Plan(c, variant, v.Proof));

            foreach (var p in v.Proof) Assert.IsTrue(session.State.Knows(p), $"{variant}: proof {p} reached");
            Assert.AreEqual(0, session.State.Rescues.Count, "no Gully rescue needed on the planned path");
            var result = session.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]);

            Assert.IsTrue(result.Ok, result.Error.ToString());
            Assert.IsTrue(result.Correct);
            Assert.AreEqual(CaseStatus.Solved, session.State.Status);
            Assert.GreaterOrEqual(result.Score!.Total, 80, $"{variant}: questions={session.State.Questions} par={c.Par}");
        }

        [TestCase("A")]
        [TestCase("B")]
        [TestCase("C")]
        public void Should_ReachEverySolutionTarget_When_PlanCoversRequiredFacts(string variant)
        {
            var c = Clockmaker;
            var session = CaseSession.Start(c, variant);
            var targets = SolutionPlanner.SolutionTargets(c, variant).ToArray();
            Play.Execute(session, SolutionPlanner.Plan(c, variant, targets));
            foreach (var t in targets) Assert.IsTrue(session.State.Knows(t), $"{variant}: {t}");
        }

        [TestCase("A")]
        [TestCase("B")]
        [TestCase("C")]
        public void Should_SolveByFollowingHintsOnly_When_PlayerIsStuck(string variant)
        {
            var c = Clockmaker;
            var session = CaseSession.Start(c, variant);
            var v = c.Variant(variant)!;
            for (var i = 0; i < 60 && !v.Proof.All(session.State.Knows); i++)
            {
                var hint = session.Hint(3);
                Assert.IsTrue(hint.Ok);
                if (hint.Kind == HintKind.Done) break;
            }
            foreach (var p in v.Proof) Assert.IsTrue(session.State.Knows(p), $"{variant}: hints reach {p}");
        }
    }

    /// <summary>Drives a session through planner actions the way a player would.</summary>
    internal static class Play
    {
        public static void Execute(CaseSession s, IEnumerable<PlanAction> plan)
        {
            foreach (var a in plan)
            {
                if (a.Produces.Length > 0 && s.State.Knows(a.Produces)) continue;
                switch (a.Kind)
                {
                    case PlanActionKind.Collect:
                        Assert.IsTrue(s.Collect(a.Target).Ok, a.ToString());
                        break;
                    case PlanActionKind.Ask:
                        for (var i = 0; i < 2 && !s.State.Knows(a.Produces); i++)
                        {
                            EnsurePatience(s, a.Suspect);
                            var r = s.AskTopic(a.Suspect, a.Target);
                            Assert.IsTrue(r.Ok, $"{a} → {r.Error}");
                        }
                        break;
                    case PlanActionKind.Present:
                        EnsurePatience(s, a.Suspect);
                        var p = s.Present(a.Suspect, a.Target);
                        Assert.IsTrue(p.Ok, $"{a} → {p.Error}");
                        break;
                    case PlanActionKind.Link:
                        var l = s.Link(a.Target, a.Second!);
                        Assert.IsTrue(l.Made || l.AlreadyMade, $"{a} → {l.Error}");
                        break;
                }
                if (a.Produces.Length > 0) Assert.IsTrue(s.State.Knows(a.Produces), $"{a} did not produce {a.Produces}");
            }
        }

        private static void EnsurePatience(CaseSession s, string suspect)
        {
            if (s.State.PatienceOf(suspect) <= 1 && !s.State.TeaUsed) s.UseTea(suspect);
        }
    }
}
