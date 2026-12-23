#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    // Interrogation: chips, free text (intent match → actor), presenting cards, Patience and Pressure.
    public sealed partial class CaseSession
    {
        public const string SilenceKey = "ui.suspect.silence";
        public const string LockedKey = "ui.suspect.locked";
        public const string PresentQuestionKey = "ui.suspect.present";

        /// <summary>A suggested question (chip). Costs 1 Patience; the 2nd ask plays repeatAnswer and revealsOnRepeat.</summary>
        public TurnResult AskTopic(string suspect, string topicId) => AskTopicCore(suspect, topicId, TurnSource.Chip, null);

        /// <summary>
        /// A typed or spoken line. Stage 1: local intent match → scripted answer. Otherwise returns NeedsActor with the
        /// request to send; the caller then calls <see cref="ApplyActorReply"/> (or <see cref="ActorFailed"/>).
        /// </summary>
        public TurnResult AskFree(string suspect, string line, string lang)
        {
            var guard = GuardSuspect(suspect);
            if (guard != CommandError.None) return TurnResult.Fail(guard, suspect);
            var topics = AvailableTopics(suspect);
            var match = IntentMatcher.Match(line, topics);
            if (match != null) return AskTopicCore(suspect, match.Topic.Id, TurnSource.IntentMatch, line);
            return new TurnResult
            {
                Suspect = suspect,
                Source = TurnSource.Actor,
                NeedsActor = true,
                Ask = PromptBuilder.Build(Case, State, suspect, line, lang, topics),
                PatienceAfter = State.PatienceOf(suspect),
                PressureAfter = State.PressureOf(suspect),
            };
        }

        /// <summary>Applies an actor reply after validation. A recognised topicId plays that topic's scripted answer.</summary>
        public TurnResult ApplyActorReply(SuspectAsk ask, SuspectReply reply)
        {
            var suspect = ask.SuspectId;
            var guard = GuardSuspect(suspect);
            if (guard != CommandError.None) return TurnResult.Fail(guard, suspect);

            var validated = ReplyValidator.Validate(reply, ask, FallbackLine(suspect, out _));
            if (validated.TopicId != null && Case.Topic(validated.TopicId) is { } t && IsTopicAvailable(t) && t.Suspect == suspect)
                return AskTopicCore(suspect, t.Id, TurnSource.ActorTopic, ask.Line) with { Validated = validated };

            var added = new List<string>();
            var s = AddCards(State, validated.Facts, "actor:" + suspect, added);
            var cost = validated.Intent == ReplyIntents.Question ? 1 : 2;
            s = SetMood(s, suspect, validated.Mood);
            s = s with { Questions = s.Questions + 1 };
            s = AppendTranscript(s, new TranscriptEntry
            {
                Suspect = suspect, Source = TurnSource.Actor, QuestionText = ask.Line,
                AnswerText = validated.Text, Mood = validated.Mood, Facts = added,
            });
            var (after, locked, rescued) = SpendPatience(ref s, suspect, cost);
            Commit(s);
            return new TurnResult
            {
                Suspect = suspect, Source = TurnSource.Actor, AnswerText = validated.Text, Mood = validated.Mood,
                NewCards = added, PatienceCost = cost, PatienceAfter = after, PressureAfter = s.PressureOf(suspect),
                Locked = locked, RescuedFacts = rescued, Validated = validated,
            };
        }

        /// <summary>The actor failed (timeout, error, kill switch): silence, no Patience cost (GDD §6.5).</summary>
        public TurnResult ActorFailed(string suspect, string line)
        {
            var guard = GuardSuspect(suspect);
            if (guard != CommandError.None) return TurnResult.Fail(guard, suspect);
            var name = Case.Suspect(suspect)!.Name;
            var text = $"{name} stares at you in silence.";
            Commit(AppendTranscript(State, new TranscriptEntry
            {
                Suspect = suspect, Source = TurnSource.Actor, QuestionText = line, AnswerKey = SilenceKey, AnswerText = text,
            }));
            return new TurnResult { Suspect = suspect, Source = TurnSource.Actor, AnswerKey = SilenceKey, AnswerText = text, PatienceAfter = State.PatienceOf(suspect) };
        }

        /// <summary>
        /// No live actor in this build (or it is switched off) and no suggested question matches the line: the suspect
        /// answers with one of their written lines in the player's language. Costs nothing: the player asked something
        /// the case has no answer for.
        /// </summary>
        public TurnResult NotUnderstood(string suspect, string line)
        {
            var guard = GuardSuspect(suspect);
            if (guard != CommandError.None) return TurnResult.Fail(guard, suspect);
            var text = FallbackLine(suspect, out var key);
            // Without written fallback lines the suspect keeps silent (localised) rather than showing a bare "…".
            key ??= SilenceKey;
            Commit(AppendTranscript(State, new TranscriptEntry
            {
                Suspect = suspect, Source = TurnSource.Actor, QuestionText = line, AnswerKey = key, AnswerText = text, Mood = State.MoodOf(suspect),
            }));
            return new TurnResult
            {
                Suspect = suspect, Source = TurnSource.Actor, AnswerKey = key, AnswerText = text, NotUnderstood = true,
                Mood = State.MoodOf(suspect), PatienceAfter = State.PatienceOf(suspect), PressureAfter = State.PressureOf(suspect),
            };
        }

        /// <summary>
        /// Shows a card. A trigger for this suspect/variant plays its reaction, adds Pressure, reveals facts and opens topics
        /// (once). Confronting the culprit-deduction's suspect adds Pressure too. Anything else is deflected. Costs 1 Patience.
        /// </summary>
        public TurnResult Present(string suspect, string cardId)
        {
            var guard = GuardSuspect(suspect);
            if (guard != CommandError.None) return TurnResult.Fail(guard, suspect);
            if (!State.Knows(cardId)) return TurnResult.Fail(CommandError.CardNotKnown, suspect);

            var s = State with { Questions = State.Questions + 1 };
            var added = new List<string>();
            var trigger = Case.Triggers.FirstOrDefault(x => x.Suspect == suspect && x.Card == cardId && x.Variants.Contains(s.Variant));
            var deduction = Case.Deduction(cardId);
            string answerText;
            string? answerKey;
            string mood;
            var pressureDelta = 0;

            if (trigger != null && !s.FiredTriggers.Contains(trigger.Id))
            {
                answerText = trigger.Reaction;
                answerKey = StringKeys.TriggerReaction(trigger.Id);
                mood = trigger.Mood;
                pressureDelta = trigger.Pressure;
                s = s with { FiredTriggers = Cow.Add(s.FiredTriggers, trigger.Id) };
                s = AddCards(s, trigger.Reveals.For(s.Variant), "trigger:" + trigger.Id, added);
                foreach (var tid in trigger.UnlocksTopics.Where(tid => !s.UnlockedTopics.Contains(tid)))
                {
                    s = s with { UnlockedTopics = Cow.Add(s.UnlockedTopics, tid) };
                    _pending.Add(new TopicUnlocked(tid));
                }
            }
            else if (trigger != null)
            {
                // DECISION: the same card again replays the reaction but adds no Pressure; it still costs 1 Patience
                // and counts toward par, like any presentation.
                answerText = trigger.Reaction;
                answerKey = StringKeys.TriggerReaction(trigger.Id);
                mood = trigger.Mood;
            }
            else if (deduction != null && deduction.Suspect == suspect && !s.Confronted.Contains(cardId))
            {
                // DECISION (Design Bible §2.2): confronting a suspect with a deduction about them raises Pressure once,
                // even when the content has no explicit trigger for that deduction.
                answerText = FallbackLine(suspect, out answerKey);
                mood = Moods.Nervous;
                pressureDelta = 1;
                s = s with { Confronted = Cow.Add(s.Confronted, cardId) };
            }
            else
            {
                answerText = FallbackLine(suspect, out answerKey);
                mood = s.MoodOf(suspect);
            }

            s = SetMood(s, suspect, mood);
            s = AppendTranscript(s, new TranscriptEntry
            {
                Suspect = suspect, Source = TurnSource.Present, QuestionKey = PresentQuestionKey, CardId = cardId,
                AnswerKey = answerKey, AnswerText = answerText, Mood = mood, Facts = added.ToArray(),
            });
            var broke = false;
            if (pressureDelta > 0) s = AddPressure(s, suspect, pressureDelta, added, out broke);
            var (after, locked, rescued) = SpendPatience(ref s, suspect, 1);
            Commit(s);
            return new TurnResult
            {
                Suspect = suspect, Source = TurnSource.Present, TriggerId = trigger?.Id, AnswerText = answerText, AnswerKey = answerKey,
                Mood = s.MoodOf(suspect), NewCards = added, PatienceCost = 1, PatienceAfter = after,
                PressureAfter = s.PressureOf(suspect), Broke = broke, Locked = locked, RescuedFacts = rescued,
            };
        }

        // ---------- internals ----------

        private TurnResult AskTopicCore(string suspect, string topicId, TurnSource source, string? line)
        {
            var guard = GuardSuspect(suspect);
            if (guard != CommandError.None) return TurnResult.Fail(guard, suspect);
            var topic = Case.Topic(topicId);
            if (topic == null || topic.Suspect != suspect) return TurnResult.Fail(CommandError.UnknownTopic, suspect);
            if (!IsTopicAvailable(topic)) return TurnResult.Fail(CommandError.TopicUnavailable, suspect);

            var v = State.Variant;
            var repeat = State.AsksOf(topicId) > 0;
            var answers = repeat && topic.RepeatAnswer != null ? topic.RepeatAnswer : topic.Answer;
            var answerKeyPart = answers.ContainsKey(v) ? v : "all";
            var answerKey = repeat && topic.RepeatAnswer != null
                ? StringKeys.TopicRepeat(topicId, answerKeyPart)
                : StringKeys.TopicAnswer(topicId, answerKeyPart);
            var answerText = PerVariant.Get(answers, v) ?? "";
            var reveals = repeat ? topic.Reveals.For(v).Concat(topic.RevealsOnRepeat.For(v)) : topic.Reveals.For(v);

            var added = new List<string>();
            var s = State with { Questions = State.Questions + 1, TopicAsks = Cow.Set(State.TopicAsks, topicId, State.AsksOf(topicId) + 1) };
            s = AddCards(s, reveals, "topic:" + topicId, added);
            s = AppendTranscript(s, new TranscriptEntry
            {
                Suspect = suspect, Source = source, TopicId = topicId, QuestionKey = StringKeys.TopicLabel(topicId),
                QuestionText = line ?? topic.Label, AnswerKey = answerKey, AnswerText = answerText,
                Mood = s.MoodOf(suspect), Facts = added.ToArray(),
            });
            var (after, locked, rescued) = SpendPatience(ref s, suspect, 1);
            Commit(s);
            return new TurnResult
            {
                Suspect = suspect, Source = source, TopicId = topicId, AnswerText = answerText, AnswerKey = answerKey,
                Mood = s.MoodOf(suspect), NewCards = added, PatienceCost = 1, PatienceAfter = after,
                PressureAfter = s.PressureOf(suspect), Locked = locked, RescuedFacts = rescued,
            };
        }

        private CommandError GuardSuspect(string suspect)
        {
            if (State.Status != CaseStatus.InProgress) return CommandError.CaseClosed;
            if (Case.Suspect(suspect) == null) return CommandError.UnknownSuspect;
            if (State.IsLocked(suspect)) return CommandError.SuspectLocked;
            return CommandError.None;
        }

        /// <summary>Spends Patience; at 0 the suspect locks and Gully supplies any required fact still missing from them.</summary>
        private (int after, bool locked, IReadOnlyList<string> rescued) SpendPatience(ref CaseState s, string suspect, int cost)
        {
            var after = System.Math.Max(0, s.PatienceOf(suspect) - cost);
            s = s with { Patience = Cow.Set(s.Patience, suspect, after) };
            _pending.Add(new PatienceChanged(suspect, after));
            if (after > 0) return (after, false, new string[0]);

            s = s with { Locked = Cow.AddDistinct(s.Locked, suspect) };
            var name = Case.Suspect(suspect)!.Name;
            s = AppendTranscript(s, new TranscriptEntry
            {
                Suspect = suspect, Source = TurnSource.Locked, AnswerKey = LockedKey, AnswerText = "I've nothing more to say to you, Detective.",
            });
            _pending.Add(new SuspectLocked(suspect));

            var v = s.Variant;
            var current = s; // ref parameters can't be captured by lambdas
            var missing = Case.Facts
                .Where(f => f.Source == suspect && f.Variants.Contains(v) && f.Required.Contains(v) && !current.Knows(f.Id))
                .Select(f => f.Id).ToArray();
            if (missing.Length == 0) return (0, true, missing);

            var added = new List<string>();
            s = AddCards(s, missing, "rescue:" + suspect, added);
            s = s with { Rescues = Cow.Add(s.Rescues, suspect), RescuedFacts = s.RescuedFacts.Concat(added).ToArray() };
            _pending.Add(new GullyRescue(suspect, added));
            return (0, true, added);
        }

        private CaseState AddPressure(CaseState s, string suspect, int delta, List<string> added, out bool broke)
        {
            var before = s.PressureOf(suspect);
            var after = System.Math.Min(CaseState.MaxPressure, before + delta);
            broke = false;
            if (after == before) return s;
            s = s with { Pressure = Cow.Set(s.Pressure, suspect, after) };
            _pending.Add(new PressureChanged(suspect, after));
            if (after < CaseState.MaxPressure || s.IsBroken(suspect)) return s;

            broke = true;
            var data = Case.Suspect(suspect)!;
            var text = PerVariant.Get(data.BreakLine, s.Variant) ?? "";
            var key = data.BreakLine != null && data.BreakLine.ContainsKey(s.Variant) ? StringKeys.SuspectBreak(suspect, s.Variant) : null;
            s = s with { Broken = Cow.Add(s.Broken, suspect) };
            s = SetMood(s, suspect, Moods.Broken);
            s = AppendTranscript(s, new TranscriptEntry { Suspect = suspect, Source = TurnSource.Break, AnswerKey = key, AnswerText = text, Mood = Moods.Broken });
            var card = CaseState.BrokenCardId(suspect);
            s = AddCard(s, card, "break:" + suspect);
            added.Add(card);
            _pending.Add(new SuspectBroke(suspect, key, text));
            return s;
        }

        private CaseState SetMood(CaseState s, string suspect, string mood)
        {
            // Once broken, a suspect stays broken.
            if (s.IsBroken(suspect) && mood != Moods.Broken) return s;
            if (s.MoodOf(suspect) == mood) return s;
            _pending.Add(new MoodChanged(suspect, mood));
            return s with { SuspectMoods = Cow.Set(s.SuspectMoods, suspect, mood) };
        }

        private static CaseState AppendTranscript(CaseState s, TranscriptEntry e) => s with { Transcript = Cow.Add(s.Transcript, e) };

        /// <summary>Rotates through the suspect's scripted fallback lines.</summary>
        private string FallbackLine(string suspect, out string? key)
        {
            var lines = Case.Suspect(suspect)?.FallbackLines ?? new string[0];
            if (lines.Count == 0)
            {
                key = null;
                return "…";
            }
            var i = State.TranscriptOf(suspect).Count() % lines.Count;
            key = StringKeys.SuspectFallback(suspect, i);
            return lines[i];
        }
    }
}
