#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>
    /// No reachable state may trap the player. Cards are never lost, so the worst state is "every suspect wasted, nothing
    /// revealed, tea gone": if Gully's rescue plus the scenes still make a correct accusation there, they do everywhere.
    /// The seeded random players then check the engine really behaves like that argument, through saves and restarts.
    /// </summary>
    public class SoftLockTests
    {
        private const int Seeds = 12;
        private const int Moves = 70;

        [TestCaseSource(typeof(ContentCases), nameof(ContentCases.Variants))]
        public void Should_StillReachProof_When_EverySuspectIsLockedWithNothingRevealed(string caseId, string variant)
        {
            var c = ContentCases.Get(caseId);
            var v = c.Variant(variant)!;
            var known = new HashSet<string>(c.Facts
                .Where(f => f.Variants.Contains(variant))
                .Where(f => c.Reports.Contains(f.Id)
                    || c.Scenes.Any(sc => sc.Hotspots.Any(h => h.Fact == f.Id))
                    || (f.Required.Contains(variant) && c.Suspect(f.Source) != null))
                .Select(f => f.Id));
            while (c.Deductions.FirstOrDefault(d => d.Variants.Contains(variant) && !known.Contains(d.Id) && d.Pair.All(known.Contains)) is { } made)
                known.Add(made.Id);

            // Two proof cards are enough to accuse, but every one must survive: Hattie's hints aim at all of them, and a hint
            // to pin a card a silent suspect never gave up would be a dead end the player pays score for.
            var lost = v.Proof.Where(p => !known.Contains(p)).ToArray();
            Assert.IsEmpty(lost, $"{caseId}/{variant}: lost for good once its suspect stops talking");
            Assert.GreaterOrEqual(v.Proof.Count, 2);
            Assert.IsTrue(c.Deductions.Any(d => d.Suspect == v.Culprit && known.Contains(d.Id)), $"{caseId}/{variant}: no deduction names the culprit");
        }

        [TestCaseSource(typeof(ContentCases), nameof(ContentCases.Variants))]
        public void Should_StillSolveOrEndUnsolved_When_PlayingRandomLegalMoves(string caseId, string variant)
        {
            var c = ContentCases.Get(caseId);
            var v = c.Variant(variant)!;
            for (var seed = 0; seed < Seeds; seed++)
            {
                var rng = new Random(seed * 7919 + variant[0]);
                var s = CaseSession.Start(c, variant);
                for (var i = 0; i < Moves && s.State.Status == CaseStatus.InProgress; i++)
                {
                    RandomMove(s, rng, v);
                    CheckInvariants(s, v, $"{caseId}/{variant} seed {seed} move {i}");
                    if (rng.Next(12) == 0) s = Restart(s);
                }

                if (s.State.Status == CaseStatus.Unsolved)
                {
                    Assert.AreEqual(0, s.AttemptsLeft);
                    Assert.AreEqual(CommandError.CaseClosed, s.Hint(3).Error, "a closed case stays closed");
                    continue;
                }
                FinishFromHere(s);
                var proof = v.Proof.Where(s.State.Knows).Take(2).ToArray();
                Assert.AreEqual(2, proof.Length, $"{caseId}/{variant} seed {seed}: proof unobtainable");
                Assert.IsTrue(s.Accuse(v.Culprit, v.Motive, v.Method, proof[0], proof[1]).Correct, $"{caseId}/{variant} seed {seed}");
            }
        }

        [TestCaseSource(typeof(ContentCases), nameof(ContentCases.Variants))]
        public void Should_AcceptOneVerdictOnly_When_EveryBundleIsTried(string caseId, string variant)
        {
            var c = ContentCases.Get(caseId);
            var v = c.Variant(variant)!;
            var everything = CaseSession.Start(c, variant).State with
            {
                Cards = UnlockGraph.Reachable(c, variant).Known.Concat(c.Suspects.Select(x => CaseState.BrokenCardId(x.Id))).ToArray(),
                Attempts = c.MaxAttempts - 1,
            };
            foreach (var who in c.Suspects)
            foreach (var motive in c.Accusation.Motives)
            foreach (var method in c.Accusation.Methods)
            {
                var right = who.Id == v.Culprit && motive.Id == v.Motive && method.Id == v.Method;
                var r = CaseSession.Resume(c, everything).Accuse(who.Id, motive.Id, method.Id, v.Proof[0], v.Proof[1]);
                Assert.AreEqual(right, r.Correct, $"{caseId}/{variant}: {who.Id} {motive.Id} {method.Id}");
                Assert.AreEqual(right ? CaseStatus.Solved : CaseStatus.Unsolved, r.Status, "the last attempt always ends the case");
            }
            // Any two proof cards do; an innocent's collapse never counts as proof.
            foreach (var a in v.Proof)
            foreach (var b in v.Proof.Where(b => b != a))
                Assert.IsTrue(CaseSession.Resume(c, everything).Accuse(v.Culprit, v.Motive, v.Method, a, b).Correct, $"{caseId}/{variant}: {a}+{b}");
            foreach (var x in c.Suspects)
                Assert.IsFalse(CaseSession.Resume(c, everything).Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], CaseState.BrokenCardId(x.Id)).Correct);
        }

        [TestCaseSource(typeof(ContentCases), nameof(ContentCases.Variants))]
        public void Should_SolveWithHintsAlone_When_PlayerNeverActs(string caseId, string variant)
        {
            var c = ContentCases.Get(caseId);
            var v = c.Variant(variant)!;
            var s = CaseSession.Start(c, variant);
            for (var i = 0; i < 80; i++)
            {
                var before = s.State.Cards.Count + s.State.UnlockedTopics.Count;
                if (s.Hint(3).Kind == HintKind.Done) break;
                Assert.Greater(s.State.Cards.Count + s.State.UnlockedTopics.Count, before, $"{caseId}/{variant}: hint {i} gave nothing");
            }
            Assert.IsTrue(v.Proof.All(s.State.Knows), $"{caseId}/{variant}");
        }

        // ---------- the random player ----------

        private static void RandomMove(CaseSession s, Random rng, VariantData v)
        {
            var c = s.Case;
            var suspect = c.Suspects[rng.Next(c.Suspects.Count)].Id;
            var cards = s.State.Cards;
            switch (rng.Next(20))
            {
                case int n when n < 5:
                    var spots = c.Scenes.SelectMany(x => x.Hotspots).ToArray();
                    s.Collect(spots[rng.Next(spots.Length)].Id);
                    break;
                case int n when n < 10:
                    var topics = s.AvailableTopics(suspect);
                    if (topics.Count > 0) s.AskTopic(suspect, topics[rng.Next(topics.Count)].Id);
                    break;
                case int n when n < 14:
                    if (cards.Count > 0) s.Present(suspect, cards[rng.Next(cards.Count)]);
                    break;
                case int n when n < 16:
                    if (cards.Count > 1) s.Link(cards[rng.Next(cards.Count)], cards[rng.Next(cards.Count)]);
                    break;
                case 16:
                    s.UseTea(suspect); // often wasted on somebody who did not need it
                    break;
                case 17:
                    s.Hint(1 + rng.Next(3));
                    break;
                case 18:
                    var ask = s.AskFree(suspect, "Lovely weather for the time of year.", "en");
                    if (ask.NeedsActor)
                        s.ApplyActorReply(ask.Ask!, new SuspectReply { Reply = "Quite.", Intent = ReplyIntents.Rude, Facts = new[] { v.Proof[0] } });
                    break;
                default:
                    if (cards.Count < 2 || rng.Next(3) > 0) break;
                    var innocent = c.Suspects.First(x => x.Id != v.Culprit).Id;
                    s.Accuse(innocent, v.Motive, v.Method, cards[0], cards[1]);
                    break;
            }
        }

        private static void CheckInvariants(CaseSession s, VariantData v, string where)
        {
            var c = s.Case;
            foreach (var id in s.State.Cards)
            {
                var info = s.Card(id);
                Assert.IsNotNull(info, $"{where}: card {id}");
                Assert.IsNotEmpty(info!.Text, $"{where}: card {id} has no text in variant {v.Id}");
                if (c.Fact(id) is { } f) Assert.IsTrue(f.Variants.Contains(v.Id), $"{where}: {id} belongs to another variant");
                if (c.Deduction(id) is { } d)
                {
                    Assert.IsTrue(d.Variants.Contains(v.Id), $"{where}: {id} belongs to another variant");
                    Assert.IsTrue(d.Suspect == null || d.Suspect == v.Culprit, $"{where}: {id} incriminates {d.Suspect}");
                }
            }
            foreach (var t in s.State.Transcript) Assert.IsNotEmpty(t.AnswerText, $"{where}: {t.Suspect} {t.Source} {t.TopicId}{t.CardId} says nothing");
            if (s.State.Status != CaseStatus.InProgress) return;

            var hint = HintEngine.Next(c, s.State);
            if (hint.Deduction is { } h)
            {
                Assert.IsTrue(h.Variants.Contains(v.Id) && (h.Suspect == null || h.Suspect == v.Culprit), $"{where}: hint points at another variant's culprit ({h.Id})");
                Assert.IsTrue(h.Pair.All(s.State.Knows), $"{where}: hint names a card the player does not have ({h.Id})");
            }
            if (hint.Action is { Kind: PlanActionKind.Present } p) Assert.IsTrue(s.State.Knows(p.Target), $"{where}: hint says show {p.Target}, not found yet");
        }

        /// <summary>Kills the app: state → save record → JSON → state.</summary>
        private static CaseSession Restart(CaseSession s)
        {
            var save = SaveData.New() with
            {
                Cases = new Dictionary<string, CaseProgress> { [s.Case.Id] = CaseProgressMapper.ToProgress(s.State) },
            };
            var loaded = SaveCodec.FromJson(SaveCodec.ToJson(save));
            var next = CaseSession.Resume(s.Case, CaseProgressMapper.ToState(s.Case.Id, loaded.Cases[s.Case.Id]));
            CollectionAssert.AreEqual(s.State.Cards, next.State.Cards);
            Assert.AreEqual((s.State.TeaUsed, s.State.Attempts, s.State.Status), (next.State.TeaUsed, next.State.Attempts, next.State.Status));
            foreach (var x in s.Case.Suspects) Assert.AreEqual(s.State.PatienceOf(x.Id), next.State.PatienceOf(x.Id));
            return next;
        }

        /// <summary>The clumsiest finish: tap everything, talk each suspect dry with their first question, pin what fits.</summary>
        private static void FinishFromHere(CaseSession s)
        {
            foreach (var h in s.Case.Scenes.SelectMany(x => x.Hotspots)) s.Collect(h.Id);
            foreach (var x in s.Case.Suspects)
                while (!s.State.IsLocked(x.Id))
                    Assert.IsTrue(s.AskTopic(x.Id, s.AvailableTopics(x.Id)[0].Id).Ok, $"{s.Case.Id}: {x.Id} cannot be asked anything");
            ContentCases.LinkAll(s);
        }
    }
}
