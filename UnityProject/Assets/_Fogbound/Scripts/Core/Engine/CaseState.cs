#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    public enum CaseStatus { InProgress, Solved, Unsolved }

    /// <summary>How a transcript line came about.</summary>
    public enum TurnSource { Chip, IntentMatch, Actor, ActorTopic, Present, Break, Locked, Tea, Rescue }

    /// <summary>
    /// One Q/A exchange in a suspect's transcript. Scripted text carries its localization key so the log can be
    /// re-rendered in another language; actor replies only have text.
    /// </summary>
    public sealed record TranscriptEntry
    {
        public string Suspect { get; init; } = "";
        public TurnSource Source { get; init; }
        public string? QuestionKey { get; init; }
        public string? QuestionText { get; init; }
        public string? AnswerKey { get; init; }
        public string AnswerText { get; init; } = "";
        public string? CardId { get; init; }
        public string? TopicId { get; init; }
        public string Mood { get; init; } = Moods.Neutral;
        public IReadOnlyList<string> Facts { get; init; } = Array.Empty<string>();
    }

    /// <summary>
    /// Immutable snapshot of one story case in progress. Every command on <see cref="CaseSession"/> produces a new one;
    /// <see cref="CaseProgressMapper"/> turns it into the save format.
    /// </summary>
    public sealed record CaseState
    {
        public const int MaxPatience = 8;
        public const int TeaPatience = 4;
        public const int MaxPressure = 3;

        public string CaseId { get; init; } = "";
        public string Variant { get; init; } = "";
        public CaseStatus Status { get; init; } = CaseStatus.InProgress;

        /// <summary>Known cards in the order found: fact ids, deduction ids and synthetic report cards (r_&lt;suspect&gt;_broken).</summary>
        public IReadOnlyList<string> Cards { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> NewCards { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Starred { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> VisitedHotspots { get; init; } = Array.Empty<string>();

        public IReadOnlyDictionary<string, int> Patience { get; init; } = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> Pressure { get; init; } = new Dictionary<string, int>();
        public IReadOnlyList<string> Broken { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Locked { get; init; } = Array.Empty<string>();
        public IReadOnlyDictionary<string, string> SuspectMoods { get; init; } = new Dictionary<string, string>();

        public IReadOnlyDictionary<string, int> TopicAsks { get; init; } = new Dictionary<string, int>();
        public IReadOnlyList<string> UnlockedTopics { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> FiredTriggers { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Confronted { get; init; } = Array.Empty<string>();

        public int Questions { get; init; }
        public int FailedLinks { get; init; }
        public int Hints { get; init; }
        public bool TeaUsed { get; init; }
        public IReadOnlyList<string> Rescues { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> RescuedFacts { get; init; } = Array.Empty<string>();
        public int Attempts { get; init; }
        public int Score { get; init; }
        public string? Rank { get; init; }

        public IReadOnlyList<TranscriptEntry> Transcript { get; init; } = Array.Empty<TranscriptEntry>();

        public bool Knows(string cardId) => Cards.Contains(cardId);
        public int PatienceOf(string suspect) => Patience.TryGetValue(suspect, out var p) ? p : MaxPatience;
        public int PressureOf(string suspect) => Pressure.TryGetValue(suspect, out var p) ? p : 0;
        public string MoodOf(string suspect) => SuspectMoods.TryGetValue(suspect, out var m) ? m : Moods.Neutral;
        public bool IsLocked(string suspect) => Locked.Contains(suspect);
        public bool IsBroken(string suspect) => Broken.Contains(suspect);
        public int AsksOf(string topicId) => TopicAsks.TryGetValue(topicId, out var n) ? n : 0;
        public IEnumerable<TranscriptEntry> TranscriptOf(string suspect) => Transcript.Where(t => t.Suspect == suspect);

        /// <summary>Synthetic report card added when a suspect's story collapses.</summary>
        public static string BrokenCardId(string suspect) => $"r_{suspect}_broken";

        public static bool IsBrokenCard(string cardId) => cardId.StartsWith("r_") && cardId.EndsWith("_broken");

        public static string SuspectOfBrokenCard(string cardId) => cardId.Substring(2, cardId.Length - 2 - "_broken".Length);
    }

    /// <summary>Copy-on-write helpers for the read-only collections in <see cref="CaseState"/>.</summary>
    internal static class Cow
    {
        public static IReadOnlyList<T> Add<T>(IReadOnlyList<T> list, T item) => list.Concat(new[] { item }).ToArray();

        public static IReadOnlyList<T> AddDistinct<T>(IReadOnlyList<T> list, T item) => list.Contains(item) ? list : Add(list, item);

        public static IReadOnlyList<T> Remove<T>(IReadOnlyList<T> list, T item) => list.Where(x => !Equals(x, item)).ToArray();

        public static IReadOnlyDictionary<TK, TV> Set<TK, TV>(IReadOnlyDictionary<TK, TV> map, TK key, TV value) where TK : notnull
        {
            var copy = map.ToDictionary(kv => kv.Key, kv => kv.Value);
            copy[key] = value;
            return copy;
        }
    }
}
