#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// The engine for one story case. Owns truth: every rule (unlocks, Patience, Pressure, deductions, accusation,
    /// hints) lives here. State is an immutable <see cref="CaseState"/> snapshot replaced by each command; presenters
    /// listen to <see cref="Changed"/>. The AI actor is consulted only through AskFree → ApplyActorReply.
    /// </summary>
    public sealed partial class CaseSession
    {
        public const string TutorialMilestone = "tutorial_complete";
        public const int FailedLinksBeforeHintOffer = 3;

        private readonly List<SessionEvent> _pending = new List<SessionEvent>();

        private CaseSession(CaseData c, CaseState state)
        {
            Case = c;
            State = state;
            Variant = c.Variant(state.Variant) ?? throw new ArgumentException($"Case {c.Id} has no variant '{state.Variant}'.");
        }

        public CaseData Case { get; }
        public VariantData Variant { get; }
        public CaseState State { get; private set; }

        /// <summary>Raised once per event after a command commits its new state (StateChanged comes last).</summary>
        public event Action<SessionEvent>? Changed;

        /// <summary>A fresh case: Gully's reports for this variant are already in the Casebook.</summary>
        public static CaseSession Start(CaseData c, string variant)
        {
            var reports = c.Reports.Where(id => c.Fact(id)?.Variants.Contains(variant) ?? false).ToArray();
            return new CaseSession(c, new CaseState { CaseId = c.Id, Variant = variant, Cards = reports });
        }

        public static CaseSession Resume(CaseData c, CaseState state)
        {
            if (state.CaseId != c.Id) throw new ArgumentException($"State is for {state.CaseId}, not {c.Id}.");
            return new CaseSession(c, state);
        }

        // ---------- queries ----------

        public IReadOnlyList<SuspectData> Suspects => Case.Suspects;

        /// <summary>Topics the player can ask this suspect now (chips), in content order.</summary>
        public IReadOnlyList<TopicData> AvailableTopics(string suspect) =>
            Case.Topics.Where(t => t.Suspect == suspect && IsTopicAvailable(t)).ToArray();

        public bool IsTopicAvailable(TopicData t) =>
            t.Variants.Contains(State.Variant) &&
            (State.UnlockedTopics.Contains(t.Id) || UnlockGraph.TopicRequirementsMet(t, State.Knows));

        /// <summary>
        /// Accuse button glows: a culprit-breaking deduction is in the Casebook, or the culprit broke. An innocent who
        /// breaks under Pressure must not look like a solved case.
        /// </summary>
        public bool AccuseReady => TutorialRules.CulpritDeductionMade(Case, State)
                                   || (Case.Variant(State.Variant) is { } v && State.Broken.Contains(v.Culprit));

        public bool HasHunch => State.Status == CaseStatus.InProgress && HintEngine.Hunch(Case, State);

        public int AttemptsLeft => Math.Max(0, Case.MaxAttempts - State.Attempts);

        public CardInfo? Card(string id) => CardCatalog.Describe(Case, State, id);

        // ---------- small commands ----------

        /// <summary>Taps a hotspot: evidence adds its card; flavour/inkwell only mark the visit.</summary>
        public CollectResult Collect(string hotspotId)
        {
            if (State.Status != CaseStatus.InProgress) return new CollectResult { Error = CommandError.CaseClosed, HotspotId = hotspotId };
            var scene = Case.Scenes.FirstOrDefault(sc => sc.Hotspots.Any(h => h.Id == hotspotId));
            var h = scene?.Hotspots.First(x => x.Id == hotspotId);
            if (scene == null || h == null) return new CollectResult { Error = CommandError.UnknownHotspot, HotspotId = hotspotId };

            var first = !State.VisitedHotspots.Contains(hotspotId);
            var s = State with { VisitedHotspots = Cow.AddDistinct(State.VisitedHotspots, hotspotId) };
            var added = false;
            var fact = h.Fact != null && (Case.Fact(h.Fact)?.Variants.Contains(s.Variant) ?? false) ? h.Fact : null;
            if (fact != null && !s.Knows(fact))
            {
                s = AddCard(s, fact, "scene:" + hotspotId);
                added = true;
            }
            Commit(s);
            return new CollectResult { HotspotId = hotspotId, SceneId = scene.Id, Kind = h.Kind, FactId = fact, NewCard = added, FirstVisit = first };
        }

        /// <summary>Mrs Pell's tea: once per case, one suspect back to 4 Patience (unlocks a locked suspect).</summary>
        public TurnResult UseTea(string suspect)
        {
            if (State.Status != CaseStatus.InProgress) return TurnResult.Fail(CommandError.CaseClosed, suspect);
            if (Case.Suspect(suspect) == null) return TurnResult.Fail(CommandError.UnknownSuspect, suspect);
            if (State.TeaUsed) return TurnResult.Fail(CommandError.TeaUsed, suspect);
            if (State.PatienceOf(suspect) >= CaseState.TeaPatience) return TurnResult.Fail(CommandError.TeaNotNeeded, suspect);

            var s = State with
            {
                TeaUsed = true,
                Patience = Cow.Set(State.Patience, suspect, CaseState.TeaPatience),
                Locked = Cow.Remove(State.Locked, suspect),
            };
            _pending.Add(new PatienceChanged(suspect, CaseState.TeaPatience));
            Commit(s);
            return new TurnResult { Suspect = suspect, Source = TurnSource.Tea, PatienceAfter = CaseState.TeaPatience };
        }

        public void ToggleStar(string cardId)
        {
            if (!State.Knows(cardId)) return;
            var starred = State.Starred.Contains(cardId) ? Cow.Remove(State.Starred, cardId) : Cow.Add(State.Starred, cardId);
            Commit(State with { Starred = starred });
        }

        /// <summary>Clears the "new" pulse on cards the player has looked at.</summary>
        public void MarkSeen(IEnumerable<string> cardIds)
        {
            var seen = new HashSet<string>(cardIds);
            if (!State.NewCards.Any(seen.Contains)) return;
            Commit(State with { NewCards = State.NewCards.Where(c => !seen.Contains(c)).ToArray() });
        }

        // ---------- plumbing ----------

        private CaseState AddCard(CaseState s, string cardId, string via)
        {
            if (s.Knows(cardId)) return s;
            _pending.Add(new CardAdded(cardId, via));
            return s with { Cards = Cow.Add(s.Cards, cardId), NewCards = Cow.AddDistinct(s.NewCards, cardId) };
        }

        private CaseState AddCards(CaseState s, IEnumerable<string> ids, string via, List<string> added)
        {
            foreach (var id in ids)
            {
                if (s.Knows(id) || !(Case.Fact(id)?.Variants.Contains(s.Variant) ?? false)) continue;
                s = AddCard(s, id, via);
                added.Add(id);
            }
            return s;
        }

        private void Commit(CaseState next)
        {
            State = next;
            var events = _pending.ToArray();
            _pending.Clear();
            foreach (var e in events) Changed?.Invoke(e);
            Changed?.Invoke(new StateChanged(State));
        }
    }
}
