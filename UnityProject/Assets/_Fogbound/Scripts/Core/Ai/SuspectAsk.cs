#nullable enable
using System;
using System.Collections.Generic;

namespace Fogbound.Core
{
    // Client ↔ proxy contract (Design Bible §5.5). Built by Core; the culprit's true account is never part of it.

    public sealed record FactRef(string Id, string Text);

    public sealed record TopicRef(string Id, string Label);

    public sealed record Exchange(string Q, string A);

    public sealed record SuspectAsk
    {
        // Persona (public character sheet — never the culprit's true account).
        public string Name { get; init; } = "";
        public int Age { get; init; }
        public string Role { get; init; } = "";
        public string Personality { get; init; } = "";
        public string SpeechStyle { get; init; } = "";
        public string CaseSummaryPublic { get; init; } = "";
        public IReadOnlyList<string> FallbackLines { get; init; } = Array.Empty<string>();

        public string CaseId { get; init; } = "";
        public string Variant { get; init; } = "";
        public string SuspectId { get; init; } = "";
        public string Lang { get; init; } = "en";
        public int Patience { get; init; }
        public int Pressure { get; init; }
        public IReadOnlyList<FactRef> Revealable { get; init; } = Array.Empty<FactRef>();
        public IReadOnlyList<TopicRef> Topics { get; init; } = Array.Empty<TopicRef>();
        public string CoverStory { get; init; } = "";
        public string? Tells { get; init; }
        public IReadOnlyList<string> Deflect { get; init; } = Array.Empty<string>();
        public IReadOnlyList<Exchange> History { get; init; } = Array.Empty<Exchange>();
        public string Line { get; init; } = "";
    }

    public static class ReplyIntents
    {
        public const string Question = "question";
        public const string Offtopic = "offtopic";
        public const string Rude = "rude";
    }

    public sealed record SuspectReply
    {
        public const string NoTopic = "none";

        public string Reply { get; init; } = "";
        public IReadOnlyList<string> Facts { get; init; } = Array.Empty<string>();
        public string TopicId { get; init; } = NoTopic;
        public string Mood { get; init; } = Moods.Neutral;
        public string Intent { get; init; } = ReplyIntents.Question;
    }
}
