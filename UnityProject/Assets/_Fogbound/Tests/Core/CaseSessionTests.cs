#nullable enable
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class CaseSessionTests
    {
        private static CaseData Clockmaker => TestContent.LoadCase("c01_clockmaker");

        private static CaseSession StartA(out List<SessionEvent> events)
        {
            var s = CaseSession.Start(Clockmaker, "A");
            var list = new List<SessionEvent>();
            s.Changed += list.Add;
            events = list;
            return s;
        }

        [Test]
        public void Should_StartWithReports_When_CaseOpens()
        {
            var s = CaseSession.Start(Clockmaker, "B");
            CollectionAssert.AreEqual(new[] { "f_tod_window", "f_cause", "f_found" }, s.State.Cards.ToArray());
            Assert.AreEqual(CaseState.MaxPatience, s.State.PatienceOf("lottie"));
            Assert.AreEqual(CaseStatus.InProgress, s.State.Status);
        }

        [Test]
        public void Should_AnswerPerVariantAndReveal_When_AskingTopic()
        {
            var a = CaseSession.Start(Clockmaker, "A");
            var r = a.AskTopic("lottie", "t_lottie_alibi");
            Assert.IsTrue(r.Ok);
            StringAssert.Contains("laughing with a man", r.AnswerText);
            Assert.AreEqual("topic.t_lottie_alibi.answer.A", r.AnswerKey);
            CollectionAssert.AreEquivalent(new[] { "f_lottie_alibi", "f_lottie_heard_man" }, r.NewCards.ToArray());
            Assert.AreEqual(7, r.PatienceAfter);
            Assert.AreEqual(1, a.State.Questions);

            var b = CaseSession.Start(Clockmaker, "B");
            var rb = b.AskTopic("lottie", "t_lottie_alibi");
            CollectionAssert.AreEqual(new[] { "f_lottie_alibi" }, rb.NewCards.ToArray());
        }

        [Test]
        public void Should_UseAllAnswer_When_TopicHasNoVariantAnswer()
        {
            var s = CaseSession.Start(Clockmaker, "C");
            var r = s.AskTopic("lottie", "t_lottie_harrow");
            Assert.AreEqual("topic.t_lottie_harrow.answer.all", r.AnswerKey);
            Assert.IsEmpty(r.NewCards);
        }

        [Test]
        public void Should_PlayRepeatAnswerAndRevealOnRepeat_When_AskedTwice()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            s.AskTopic("lottie", "t_lottie_alibi");
            var first = s.AskTopic("lottie", "t_lottie_evenings");
            Assert.IsFalse(first.NewCards.Contains("f_lottie_designs"));
            var second = s.AskTopic("lottie", "t_lottie_evenings");
            CollectionAssert.Contains(second.NewCards.ToArray(), "f_lottie_designs");
            StringAssert.Contains(".repeat.", second.AnswerKey);
        }

        [Test]
        public void Should_RefuseTopic_When_RequirementsUnmet()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            Assert.IsFalse(s.AvailableTopics("crane").Any(t => t.Id == "t_crane_letter"));
            Assert.AreEqual(CommandError.TopicUnavailable, s.AskTopic("crane", "t_crane_letter").Error);
            Assert.AreEqual(CommandError.UnknownTopic, s.AskTopic("crane", "t_lottie_alibi").Error);
            Assert.AreEqual(CommandError.UnknownSuspect, s.AskTopic("nobody", "t_lottie_alibi").Error);
            Assert.AreEqual(CaseState.MaxPatience, s.State.PatienceOf("crane"), "failed commands cost nothing");
        }

        [Test]
        public void Should_AddCardOnce_When_CollectingHotspot()
        {
            var s = StartA(out var events);
            var r = s.Collect("h_clocks");
            Assert.IsTrue(r.NewCard);
            Assert.AreEqual("f_clocks_stopped", r.FactId);
            Assert.IsTrue(events.OfType<CardAdded>().Any(e => e.CardId == "f_clocks_stopped"));
            Assert.IsFalse(s.Collect("h_clocks").NewCard);
            var flavour = s.Collect("h_door");
            Assert.AreEqual(HotspotKinds.Flavour, flavour.Kind);
            Assert.IsNull(flavour.FactId);
            Assert.AreEqual(CommandError.UnknownHotspot, s.Collect("h_nope").Error);
        }

        [Test]
        public void Should_RaisePressureAndReveal_When_PresentingTrigger()
        {
            var s = StartA(out var events);
            s.Collect("h_floor");
            var r = s.Present("crane", "f_floor_item");
            Assert.AreEqual("x_crane_cab", r.TriggerId);
            Assert.AreEqual(1, r.PressureAfter);
            Assert.AreEqual(Moods.Nervous, r.Mood);
            CollectionAssert.Contains(r.NewCards.ToArray(), "f_crane_went_out");
            Assert.AreEqual(7, r.PatienceAfter);
            Assert.IsTrue(events.OfType<PressureChanged>().Any(e => e.Suspect == "crane" && e.Value == 1));

            var again = s.Present("crane", "f_floor_item");
            Assert.AreEqual(1, again.PressureAfter, "a trigger adds Pressure once");
            Assert.IsEmpty(again.NewCards);
        }

        [Test]
        public void Should_DeflectWithoutPressure_When_CardIsNoTrigger()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            var r = s.Present("pymm", "f_tod_window");
            Assert.IsNull(r.TriggerId);
            Assert.AreEqual(0, r.PressureAfter);
            Assert.AreEqual(7, r.PatienceAfter);
            CollectionAssert.Contains(Clockmaker.Suspect("pymm")!.FallbackLines.ToArray(), r.AnswerText);
            Assert.AreEqual(CommandError.CardNotKnown, s.Present("pymm", "f_bottle").Error);
        }

        [Test]
        public void Should_BreakCulprit_When_PressureReachesThree()
        {
            var c = Clockmaker;
            var s = StartA(out var events);
            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_crane_alibi_false", "f_clock_smudge" }));
            if (!s.State.FiredTriggers.Contains("x_crane_cab")) s.Present("crane", "f_floor_item");
            s.Present("crane", "f_clock_smudge");
            var r = s.Present("crane", "d_crane_alibi_false");

            Assert.IsTrue(r.Broke);
            Assert.AreEqual(3, r.PressureAfter);
            Assert.AreEqual(Moods.Broken, s.State.MoodOf("crane"));
            Assert.IsTrue(s.State.Knows(CaseState.BrokenCardId("crane")));
            Assert.IsTrue(events.OfType<SuspectBroke>().Any(e => e.Suspect == "crane" && e.BreakText.Length > 0));
            Assert.IsTrue(s.AccuseReady);
            Assert.AreEqual(CardTypes.Report, s.Card(CaseState.BrokenCardId("crane"))!.Type);
        }

        [Test]
        public void Should_NotCallTheCaseSolved_When_AnInnocentBreaks()
        {
            var c = Clockmaker;
            var fresh = CaseSession.Start(c, "A").State;
            Assert.IsFalse(CaseSession.Resume(c, fresh with { Broken = new[] { "lottie" } }).AccuseReady);
            Assert.IsTrue(CaseSession.Resume(c, fresh with { Broken = new[] { "crane" } }).AccuseReady);
        }

        [Test]
        public void Should_TeachTheRelationOnly_When_PairIsWrong()
        {
            var c = Clockmaker;
            var s = CaseSession.Resume(c, CaseSession.Start(c, "A").State with { Cards = new[] { "f_tod_window", "f_cause", "f_found" } });
            Assert.AreEqual(LinkMiss.PartnerNotFound, s.Link("f_tod_window", "f_cause").Miss, "the window of death matters, the clocks are not found yet");
            s = CaseSession.Resume(c, s.State with { Cards = new[] { "f_tod_window", "f_cause", "f_found", "f_clocks_stopped" } });
            Assert.AreEqual(LinkMiss.PartnerInCasebook, s.Link("f_tod_window", "f_cause").Miss);
            Assert.AreEqual(LinkMiss.NothingToSettle, s.Link("f_cause", "f_found").Miss);
            var right = s.Link("f_clocks_stopped", "f_tod_window");
            Assert.AreEqual(LinkMiss.None, right.Miss);
        }

        [Test]
        public void Should_RaisePressure_When_ConfrontedWithOwnDeduction()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_snuff_clock" }));
            var r = s.Present("crane", "d_snuff_clock");
            Assert.AreEqual(1, r.PressureAfter, "no trigger exists for d_snuff_clock; the confrontation rule applies");
            Assert.AreEqual(1, s.Present("crane", "d_snuff_clock").PressureAfter, "only once per deduction");
        }

        [Test]
        public void Should_LockAndRescueRequiredFacts_When_PatienceRunsOut()
        {
            var s = StartA(out var events);
            for (var i = 0; i < 8; i++) s.AskTopic("lottie", "t_lottie_harrow");
            Assert.IsTrue(s.State.IsLocked("lottie"));
            Assert.AreEqual(CommandError.SuspectLocked, s.AskTopic("lottie", "t_lottie_alibi").Error);
            var rescue = events.OfType<GullyRescue>().Single();
            CollectionAssert.Contains(rescue.Facts.ToArray(), "f_lottie_heard_man");
            Assert.IsTrue(s.State.Knows("f_lottie_heard_man"));
            Assert.AreEqual(CardTypes.Report, s.Card("f_lottie_heard_man")!.Type, "rescued testimony shows as a report card");
            Assert.AreEqual(1, s.State.Rescues.Count);
        }

        [Test]
        public void Should_RestoreFourPatienceOnce_When_TeaServed()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            Assert.AreEqual(CommandError.TeaNotNeeded, s.UseTea("pymm").Error);
            for (var i = 0; i < 8; i++) s.AskTopic("pymm", "t_pymm_harrow");
            Assert.IsTrue(s.State.IsLocked("pymm"));
            var tea = s.UseTea("pymm");
            Assert.IsTrue(tea.Ok);
            Assert.AreEqual(4, s.State.PatienceOf("pymm"));
            Assert.IsFalse(s.State.IsLocked("pymm"));
            Assert.AreEqual(CommandError.TeaUsed, s.UseTea("crane").Error);
        }

        [Test]
        public void Should_MakeDeductionAndFireTutorialMilestone_When_LinkingClocksAndTimeOfDeath()
        {
            var s = StartA(out var events);
            s.Collect("h_clocks");
            var r = s.Link("f_tod_window", "f_clocks_stopped");
            Assert.IsTrue(r.Made);
            Assert.AreEqual("d_time_faked", r.DeductionId);
            Assert.IsTrue(s.State.Knows("d_time_faked"));
            Assert.IsTrue(events.OfType<MilestoneReached>().Any(m => m.Name == CaseSession.TutorialMilestone));
            Assert.IsTrue(s.Link("f_clocks_stopped", "f_tod_window").AlreadyMade);
            Assert.AreEqual(CardTypes.Deduction, s.Card("d_time_faked")!.Type);
        }

        [Test]
        public void Should_OfferHint_When_ThreeLinksFailInARow()
        {
            var s = StartA(out var events);
            Assert.IsFalse(s.Link("f_tod_window", "f_cause").OfferHint);
            Assert.IsFalse(s.Link("f_tod_window", "f_found").OfferHint);
            Assert.IsTrue(s.Link("f_cause", "f_found").OfferHint);
            Assert.AreEqual(3, events.OfType<DeductionFailed>().Count());
            Assert.AreEqual(CommandError.SameCard, s.Link("f_cause", "f_cause").Error);
            Assert.AreEqual(CommandError.CardNotKnown, s.Link("f_cause", "f_bottle").Error);
        }

        [Test]
        public void Should_NotMakeOtherVariantsDeduction_When_Linking()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "B");
            Play.Execute(s, SolutionPlanner.Plan(c, "B", new[] { "f_clock_smudge" }));
            s.Collect("h_desk_letter");
            Assert.IsFalse(s.Link("f_clock_smudge", "f_crane_letter").Made, "d_snuff_clock only exists in A");
        }

        [Test]
        public void Should_SayOnlyWhichGroupFails_When_AccusationIsWrong()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            var v = c.Variant("A")!;
            Play.Execute(s, SolutionPlanner.Plan(c, "A", v.Proof));

            var wrongWhy = s.Accuse("crane", "m_debt", v.Method, v.Proof[0], v.Proof[1]);
            Assert.IsFalse(wrongWhy.Correct);
            Assert.IsTrue(wrongWhy.SuspectAndProofHold);
            Assert.IsFalse(wrongWhy.MotiveAndMethodHold);
            Assert.AreEqual(2, wrongWhy.AttemptsLeft);
            Assert.IsNull(wrongWhy.Score, "no score until the case ends");

            var wrongWho = s.Accuse("pymm", v.Motive, v.Method, v.Proof[0], v.Proof[1]);
            Assert.IsFalse(wrongWho.SuspectAndProofHold);
            Assert.IsTrue(wrongWho.MotiveAndMethodHold);

            var right = s.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]);
            Assert.IsTrue(right.Correct);
            Assert.AreEqual(2 * Scoring.PerFailedAttempt, right.Score!.AttemptPenalty);
            Assert.AreEqual(CommandError.CaseClosed, s.AskTopic("crane", "t_crane_alibi").Error);
        }

        [Test]
        public void Should_EndUnsolvedAndCapScore_When_AttemptsRunOut()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            var v = c.Variant("A")!;
            Play.Execute(s, SolutionPlanner.Plan(c, "A", v.Proof));
            AccusationResult last = null!;
            for (var i = 0; i < c.MaxAttempts; i++) last = s.Accuse(v.Culprit, "m_debt", v.Method, v.Proof[0], v.Proof[1]);
            Assert.AreEqual(CaseStatus.Unsolved, last.Status);
            Assert.LessOrEqual(last.Score!.Total, Scoring.UnsolvedCap);
            Assert.AreEqual(CommandError.CaseClosed, s.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]).Error);
        }

        [Test]
        public void Should_RejectBundle_When_ProofCardsUnknownOrDuplicate()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            Assert.AreEqual(CommandError.InvalidAccusation, s.Accuse("crane", "m_exposure", "x_laudanum_cocoa", "f_floor_item", "f_tod_window").Error);
            Assert.AreEqual(CommandError.InvalidAccusation, s.Accuse("crane", "m_exposure", "x_laudanum_cocoa", "f_tod_window", "f_tod_window").Error);
            Assert.AreEqual(0, s.State.Attempts, "invalid bundles don't use an attempt");
        }

        [Test]
        public void Should_MatchChipOffline_When_FreeTextHitsAlias()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            var r = s.AskFree("lottie", "So, Miss Harrow — where were you?", "en");
            Assert.IsFalse(r.NeedsActor);
            Assert.AreEqual(TurnSource.IntentMatch, r.Source);
            Assert.AreEqual("t_lottie_alibi", r.TopicId);

            var vi = CaseSession.Start(Clockmaker, "A").AskFree("lottie", "toi qua co o dau", "vi");
            Assert.AreEqual("t_lottie_alibi", vi.TopicId, "Vietnamese alias matches without diacritics");
        }

        [Test]
        public void Should_BuildSafeActorRequest_When_NoAliasMatches()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "B");
            var r = s.AskFree("lottie", "Do you like turnips?", "en");
            Assert.IsTrue(r.NeedsActor);
            var ask = r.Ask!;
            Assert.AreEqual("lottie", ask.SuspectId);
            StringAssert.DoesNotContain("In truth", ask.CoverStory);
            StringAssert.DoesNotStartWith("LIE:", ask.CoverStory);
            var allowed = s.AvailableTopics("lottie").SelectMany(t => t.Reveals.For("B").Concat(t.RevealsOnRepeat.For("B"))).ToHashSet();
            Assert.IsTrue(ask.Revealable.All(f => allowed.Contains(f.Id)));
            Assert.AreEqual(CaseState.MaxPatience, s.State.PatienceOf("lottie"), "no cost until the reply is applied");
        }

        [Test]
        public void Should_DropUnrevealableFacts_When_ApplyingActorReply()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            var ask = s.AskFree("lottie", "Do you like turnips?", "en").Ask!;
            var r = s.ApplyActorReply(ask, new SuspectReply
            {
                Reply = "Turnips? I was at my class till ten.", Facts = new[] { "f_lottie_alibi", "f_crane_went_out" }, Intent = "question",
            });
            CollectionAssert.AreEqual(new[] { "f_lottie_alibi" }, r.NewCards.ToArray());
            CollectionAssert.Contains(r.Validated!.RejectedFacts.ToArray(), "f_crane_went_out");
            Assert.IsFalse(s.State.Knows("f_crane_went_out"));
            Assert.AreEqual(7, r.PatienceAfter);
        }

        [Test]
        public void Should_PlayScriptedAnswer_When_ActorNamesATopic()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            var ask = s.AskFree("lottie", "Turnip soup?", "en").Ask!;
            var r = s.ApplyActorReply(ask, new SuspectReply { Reply = "Model words", TopicId = "t_lottie_alibi" });
            Assert.AreEqual(TurnSource.ActorTopic, r.Source);
            StringAssert.Contains("Birkbeck", r.AnswerText);
            CollectionAssert.Contains(r.NewCards.ToArray(), "f_lottie_heard_man");
        }

        [Test]
        public void Should_UseFallbackAndCostTwo_When_ReplyUnsafeAndRude()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            var ask = s.AskFree("crane", "Turnips?", "en").Ask!;
            var r = s.ApplyActorReply(ask, new SuspectReply { Reply = "As an AI language model I cannot", Intent = "rude", Facts = new[] { "f_crane_alibi" } });
            CollectionAssert.Contains(c.Suspect("crane")!.FallbackLines.ToArray(), r.AnswerText);
            Assert.IsEmpty(r.NewCards);
            Assert.AreEqual(2, r.PatienceCost);
            Assert.IsTrue(r.Validated!.UsedFallback);
        }

        [Test]
        public void Should_AnswerWithAWrittenLineForFree_When_NoActorAndNothingMatches()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            var before = s.State;
            var asked = s.AskFree("pymm", "Zebra quantum?", "vi");
            Assert.IsTrue(asked.NeedsActor);
            var r = s.NotUnderstood("pymm", "Zebra quantum?");
            Assert.IsTrue(r.Ok && r.NotUnderstood);
            Assert.AreEqual((0, before.PatienceOf("pymm"), before.Questions), (r.PatienceCost, s.State.PatienceOf("pymm"), s.State.Questions));
            StringAssert.StartsWith("suspect.pymm.fallback", r.AnswerKey, "a localised line, not English text");
            Assert.AreEqual(r.AnswerKey, s.State.TranscriptOf("pymm").Last().AnswerKey);
        }

        [Test]
        public void Should_CostNothing_When_ActorFails()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            var r = s.ActorFailed("pymm", "Hello?");
            Assert.AreEqual(CaseSession.SilenceKey, r.AnswerKey);
            Assert.AreEqual(CaseState.MaxPatience, s.State.PatienceOf("pymm"));
        }

        [Test]
        public void Should_KeepTranscriptWithKeys_When_Talking()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            s.AskTopic("pymm", "t_pymm_alibi");
            s.Present("pymm", "f_cause");
            var log = s.State.TranscriptOf("pymm").ToArray();
            Assert.AreEqual(2, log.Length);
            Assert.AreEqual("topic.t_pymm_alibi.label", log[0].QuestionKey);
            Assert.AreEqual(TurnSource.Present, log[1].Source);
            Assert.AreEqual("f_cause", log[1].CardId);
        }

        [Test]
        public void Should_NudgeThenPointThenReveal_When_AskingHints()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            var first = s.Hint(1);
            Assert.AreNotEqual(HintKind.Done, first.Kind);
            Assert.AreEqual(1, s.State.Hints);

            s.Collect("h_clocks");
            Assert.IsTrue(s.HasHunch, "clocks + time of death can be linked");
            var pointer = s.Hint(2);
            Assert.AreEqual(HintKind.Pair, pointer.Kind);
            Assert.AreEqual("d_time_faked", pointer.DeductionId);
            Assert.IsFalse(s.State.Knows("d_time_faked"));
            var reveal = s.Hint(3);
            Assert.IsTrue(s.State.Knows("d_time_faked"));
            CollectionAssert.Contains(reveal.NewCards.ToArray(), "d_time_faked");
            Assert.AreEqual(3, s.State.Hints);
        }

        [Test]
        public void Should_TrackStarsAndNewCards_When_PlayerOrganisesCasebook()
        {
            var s = CaseSession.Start(Clockmaker, "A");
            s.Collect("h_cup");
            Assert.IsTrue(s.State.NewCards.Contains("f_cocoa_cup"));
            s.MarkSeen(new[] { "f_cocoa_cup" });
            Assert.IsFalse(s.State.NewCards.Contains("f_cocoa_cup"));
            s.ToggleStar("f_cocoa_cup");
            Assert.IsTrue(s.State.Starred.Contains("f_cocoa_cup"));
            s.ToggleStar("f_cocoa_cup");
            Assert.IsFalse(s.State.Starred.Contains("f_cocoa_cup"));
        }

        [Test]
        public void Should_RoundTripState_When_MappedThroughSave()
        {
            var c = Clockmaker;
            var s = CaseSession.Start(c, "A");
            Play.Execute(s, SolutionPlanner.Plan(c, "A", new[] { "d_crane_alibi_false" }));
            s.ToggleStar("f_floor_item");
            var progress = CaseProgressMapper.ToProgress(s.State, null, new[] { "tb_scene" });
            var json = SaveCodec.ToJson(SaveData.New() with { Cases = new Dictionary<string, CaseProgress> { [c.Id] = progress } });
            var back = CaseProgressMapper.ToState(c.Id, SaveCodec.FromJson(json).Cases[c.Id]);

            Assert.AreEqual(SaveCodec.ToJson(SaveData.New() with { Cases = new Dictionary<string, CaseProgress> { [c.Id] = CaseProgressMapper.ToProgress(back, null, new[] { "tb_scene" }) } }), json);
            var resumed = CaseSession.Resume(c, back);
            Assert.IsTrue(resumed.State.Knows("d_crane_alibi_false"));
            Assert.AreEqual(s.State.Transcript.Count, resumed.State.Transcript.Count);
            StringAssert.Contains("\"source\":\"chip\"", json, "enums saved as readable strings");
        }
    }
}
