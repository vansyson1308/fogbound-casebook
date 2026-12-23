#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    // The Board (deductions), Hattie's hints and the accusation.
    public sealed partial class CaseSession
    {
        /// <summary>Pins two cards together. A valid pair for this variant becomes a deduction card.</summary>
        public LinkResult Link(string cardA, string cardB)
        {
            if (State.Status != CaseStatus.InProgress) return new LinkResult { Error = CommandError.CaseClosed, CardA = cardA, CardB = cardB };
            if (cardA == cardB) return new LinkResult { Error = CommandError.SameCard, CardA = cardA, CardB = cardB };
            if (!State.Knows(cardA) || !State.Knows(cardB)) return new LinkResult { Error = CommandError.CardNotKnown, CardA = cardA, CardB = cardB };

            var d = Case.Deductions.FirstOrDefault(x =>
                x.Variants.Contains(State.Variant) && x.Pair.Contains(cardA) && x.Pair.Contains(cardB));
            if (d != null && State.Knows(d.Id))
                return new LinkResult { CardA = cardA, CardB = cardB, DeductionId = d.Id, AlreadyMade = true, Suspect = d.Suspect };

            if (d == null)
            {
                var fails = State.FailedLinks + 1;
                var offer = fails >= FailedLinksBeforeHintOffer;
                _pending.Add(new DeductionFailed(cardA, cardB, offer));
                Commit(State with { FailedLinks = offer ? 0 : fails });
                return new LinkResult { CardA = cardA, CardB = cardB, OfferHint = offer, Miss = WhyWrong(cardA, cardB) };
            }

            var s = MakeDeduction(State with { FailedLinks = 0 }, d);
            Commit(s);
            return new LinkResult { CardA = cardA, CardB = cardB, DeductionId = d.Id, Made = true, Suspect = d.Suspect };
        }

        /// <summary>Teaches the relation (a claim against a fact) without naming a card or saying which of the two matters.</summary>
        private LinkMiss WhyWrong(string cardA, string cardB)
        {
            var open = Case.Deductions.Where(d => d.Variants.Contains(State.Variant) && !State.Knows(d.Id)
                                                  && (d.Pair.Contains(cardA) || d.Pair.Contains(cardB))).ToArray();
            if (open.Length == 0) return LinkMiss.NothingToSettle;
            return open.Any(d => d.Pair.All(State.Knows)) ? LinkMiss.PartnerInCasebook : LinkMiss.PartnerNotFound;
        }

        /// <summary>
        /// A hint at <paramref name="tier"/>: 1 nudge, 2 pointer, 3 reveal (does it for you). Every hint costs score.
        /// DECISION: tier 3 hands over the next card directly (no Patience spent) or makes the deduction; each call,
        /// whatever its tier, counts as one hint (−5).
        /// </summary>
        public HintResult Hint(int tier)
        {
            if (State.Status != CaseStatus.InProgress) return new HintResult { Error = CommandError.CaseClosed };
            tier = System.Math.Max(1, System.Math.Min(3, tier));
            var target = HintEngine.Next(Case, State);
            var s = State with { Hints = State.Hints + 1 };
            var added = new List<string>();
            var a = target.Action;
            var result = new HintResult { Tier = tier, Kind = target.Kind };

            switch (target.Kind)
            {
                case HintKind.Scene:
                    result = result with { HotspotId = a!.Target, SceneId = Case.Scenes.First(sc => sc.Hotspots.Any(h => h.Id == a.Target)).Id };
                    if (tier == 3) s = AddCards(s, new[] { a.Produces }, "hint", added);
                    break;
                case HintKind.Topic:
                    result = result with { Suspect = a!.Suspect, TopicId = a.Target };
                    if (tier == 3) s = AddCards(s, new[] { a.Produces }, "hint", added);
                    break;
                case HintKind.Present:
                    result = result with { Suspect = a!.Suspect, CardA = a.Target };
                    if (tier == 3)
                    {
                        if (a.Produces.Length > 0) s = AddCards(s, new[] { a.Produces }, "hint", added);
                        else s = OpenTopicsOf(s, a);
                    }
                    break;
                case HintKind.Pair:
                    var d = target.Deduction!;
                    result = result with { DeductionId = d.Id, CardA = d.Pair[0], CardB = d.Pair[1], Suspect = d.Suspect };
                    if (tier == 3 && d.Pair.All(s.Knows))
                    {
                        s = MakeDeduction(s, d);
                        added.Add(d.Id);
                    }
                    break;
            }
            result = result with { NewCards = added };
            _pending.Add(new HintGiven(result));
            Commit(s);
            return result;
        }

        /// <summary>
        /// The accusation is one bundle (Design Bible §2.1): who + motive + method + two proof cards. A wrong bundle only
        /// says which category group fails, never which slot. After the last attempt the case is Unsolved.
        /// </summary>
        public AccusationResult Accuse(string who, string motive, string method, string proofA, string proofB)
        {
            if (State.Status != CaseStatus.InProgress) return new AccusationResult { Error = CommandError.CaseClosed, Status = State.Status };
            if (AttemptsLeft <= 0) return new AccusationResult { Error = CommandError.NoAttemptsLeft, Status = State.Status };
            var valid = Case.Suspect(who) != null
                        && Case.Accusation.Motives.Any(m => m.Id == motive)
                        && Case.Accusation.Methods.Any(m => m.Id == method)
                        && proofA != proofB && State.Knows(proofA) && State.Knows(proofB);
            if (!valid) return new AccusationResult { Error = CommandError.InvalidAccusation, Status = State.Status, AttemptsLeft = AttemptsLeft };

            var v = Variant;
            var culprit = who == v.Culprit;
            var motiveOk = motive == v.Motive;
            var methodOk = method == v.Method;
            var validProofs = new[] { proofA, proofB }.Count(v.Proof.Contains);
            var correct = culprit && motiveOk && methodOk && validProofs == 2;
            var failedBefore = State.Attempts;
            var attempts = State.Attempts + 1;
            var left = System.Math.Max(0, Case.MaxAttempts - attempts);

            var status = correct ? CaseStatus.Solved : left == 0 ? CaseStatus.Unsolved : CaseStatus.InProgress;
            ScoreBreakdown? score = null;
            var s = State with { Attempts = attempts, Status = status };
            if (status != CaseStatus.InProgress)
            {
                score = Scoring.Score(culprit, motiveOk, methodOk, validProofs, State.Questions, Case.Par, State.Hints,
                    State.Rescues.Count, correct ? failedBefore : attempts - 1, unsolved: !correct);
                s = s with { Score = score.Total, Rank = score.Rank };
            }

            var result = new AccusationResult
            {
                Correct = correct,
                SuspectAndProofHold = culprit && validProofs == 2,
                MotiveAndMethodHold = motiveOk && methodOk,
                AttemptsLeft = left,
                Status = status,
                Score = score,
            };
            _pending.Add(new AccusationMade(result));
            Commit(s);
            return result;
        }

        // ---------- internals ----------

        private CaseState MakeDeduction(CaseState s, DeductionData d)
        {
            s = AddCard(s, d.Id, "board");
            _pending.Add(new DeductionMade(d.Id));
            if (Case.TutorialBeats.Any(b => b.MilestoneOnDeduction == d.Id)) _pending.Add(new MilestoneReached(TutorialMilestone));
            return s;
        }

        private CaseState OpenTopicsOf(CaseState s, PlanAction present)
        {
            var trigger = Case.Triggers.FirstOrDefault(x => x.Suspect == present.Suspect && x.Card == present.Target && x.Variants.Contains(s.Variant));
            if (trigger == null) return s;
            foreach (var tid in trigger.UnlocksTopics.Where(tid => !s.UnlockedTopics.Contains(tid)))
            {
                s = s with { UnlockedTopics = Cow.Add(s.UnlockedTopics, tid) };
                _pending.Add(new TopicUnlocked(tid));
            }
            return s;
        }
    }
}
