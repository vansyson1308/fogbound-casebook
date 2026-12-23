#nullable enable
using System;
using System.Collections.Generic;

namespace Fogbound.Core
{
    public enum CommandError
    {
        None, CaseClosed, UnknownSuspect, SuspectLocked, UnknownTopic, TopicUnavailable, UnknownHotspot,
        CardNotKnown, SameCard, TeaUsed, TeaNotNeeded, NoAttemptsLeft, InvalidAccusation, NothingToHint,
        /// <summary>Story case past its free hints with none owned: offer the hint bundle (never in the daily).</summary>
        HintsExhausted,
    }

    /// <summary>Outcome of a question, a presented card or a free-text line.</summary>
    public sealed record TurnResult
    {
        public CommandError Error { get; init; }
        public bool Ok => Error == CommandError.None;
        public string Suspect { get; init; } = "";
        public TurnSource Source { get; init; }
        public string? TopicId { get; init; }
        public string? TriggerId { get; init; }
        public string AnswerText { get; init; } = "";
        public string? AnswerKey { get; init; }
        public string Mood { get; init; } = Moods.Neutral;
        public IReadOnlyList<string> NewCards { get; init; } = Array.Empty<string>();
        public int PatienceCost { get; init; }
        public int PatienceAfter { get; init; }
        public int PressureAfter { get; init; }
        public bool Broke { get; init; }
        public bool Locked { get; init; }
        public IReadOnlyList<string> RescuedFacts { get; init; } = Array.Empty<string>();

        /// <summary>Free text matched no topic: call the actor with <see cref="Ask"/>, then ApplyActorReply.</summary>
        public bool NeedsActor { get; init; }
        public SuspectAsk? Ask { get; init; }
        public ValidatedReply? Validated { get; init; }

        /// <summary>Answered on the device with a written line because nothing in the case matches the question. Free.</summary>
        public bool NotUnderstood { get; init; }

        public static TurnResult Fail(CommandError e, string suspect = "") => new TurnResult { Error = e, Suspect = suspect };
    }

    public sealed record CollectResult
    {
        public CommandError Error { get; init; }
        public bool Ok => Error == CommandError.None;
        public string HotspotId { get; init; } = "";
        public string SceneId { get; init; } = "";
        public string Kind { get; init; } = HotspotKinds.Evidence;
        public string? FactId { get; init; }
        public bool NewCard { get; init; }
        public bool FirstVisit { get; init; }
    }

    public enum LinkMiss
    {
        None,
        /// <summary>Neither card contradicts anything that is still open.</summary>
        NothingToSettle,
        /// <summary>One of the two contradicts another card the player already holds.</summary>
        PartnerInCasebook,
        /// <summary>One of the two matters, but the card it contradicts has not been found.</summary>
        PartnerNotFound,
    }

    public sealed record LinkResult
    {
        public CommandError Error { get; init; }
        public bool Ok => Error == CommandError.None;
        public string CardA { get; init; } = "";
        public string CardB { get; init; } = "";
        public string? DeductionId { get; init; }
        public bool Made { get; init; }
        public bool AlreadyMade { get; init; }
        public bool OfferHint { get; init; }
        public string? Suspect { get; init; }
        /// <summary>Why a wrong pair is wrong (what kind of card is missing, never which).</summary>
        public LinkMiss Miss { get; init; }
    }

    public sealed record AccusationResult
    {
        public CommandError Error { get; init; }
        public bool Ok => Error == CommandError.None;
        public bool Correct { get; init; }
        /// <summary>"Your proof holds" — suspect and both proof cards right (never says which).</summary>
        public bool SuspectAndProofHold { get; init; }
        /// <summary>"Your reasoning about why and how holds" — motive and method both right.</summary>
        public bool MotiveAndMethodHold { get; init; }
        public int AttemptsLeft { get; init; }
        public CaseStatus Status { get; init; }
        public ScoreBreakdown? Score { get; init; }
    }

    public enum HintKind { Scene, Topic, Present, Pair, Done }

    public sealed record HintResult
    {
        public CommandError Error { get; init; }
        public bool Ok => Error == CommandError.None;
        public int Tier { get; init; }
        public HintKind Kind { get; init; }
        public string? SceneId { get; init; }
        public string? HotspotId { get; init; }
        public string? Suspect { get; init; }
        public string? TopicId { get; init; }
        public string? CardA { get; init; }
        public string? CardB { get; init; }
        public string? DeductionId { get; init; }
        public IReadOnlyList<string> NewCards { get; init; } = Array.Empty<string>();
    }

    // ---------- events (raised after the state snapshot is replaced) ----------

    public abstract record SessionEvent;
    public sealed record CardAdded(string CardId, string Via) : SessionEvent;
    public sealed record TopicUnlocked(string TopicId) : SessionEvent;
    public sealed record PatienceChanged(string Suspect, int Value) : SessionEvent;
    public sealed record PressureChanged(string Suspect, int Value) : SessionEvent;
    public sealed record MoodChanged(string Suspect, string Mood) : SessionEvent;
    public sealed record SuspectBroke(string Suspect, string? BreakKey, string BreakText) : SessionEvent;
    public sealed record SuspectLocked(string Suspect) : SessionEvent;
    public sealed record GullyRescue(string Suspect, IReadOnlyList<string> Facts) : SessionEvent;
    public sealed record DeductionMade(string DeductionId) : SessionEvent;
    public sealed record DeductionFailed(string CardA, string CardB, bool OfferHint) : SessionEvent;
    public sealed record HintGiven(HintResult Hint) : SessionEvent;
    public sealed record AccusationMade(AccusationResult Result) : SessionEvent;
    public sealed record MilestoneReached(string Name) : SessionEvent;
    public sealed record StateChanged(CaseState State) : SessionEvent;
}
