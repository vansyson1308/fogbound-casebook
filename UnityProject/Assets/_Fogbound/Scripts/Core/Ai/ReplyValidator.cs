#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// An actor reply after validation. When <see cref="TopicId"/> is set the engine plays that topic's scripted answer
    /// instead of <see cref="Text"/> (Design Bible §2.3).
    /// </summary>
    public sealed record ValidatedReply
    {
        public string Text { get; init; } = "";
        public IReadOnlyList<string> Facts { get; init; } = Array.Empty<string>();
        public string? TopicId { get; init; }
        public string Mood { get; init; } = Moods.Neutral;
        public string Intent { get; init; } = ReplyIntents.Question;
        public IReadOnlyList<string> RejectedFacts { get; init; } = Array.Empty<string>();
        public string? RejectedTopic { get; init; }
        /// <summary>Why the text was replaced by a fallback line (safety reason), or null.</summary>
        public string? FilteredReason { get; init; }
        public bool UsedFallback => FilteredReason != null;
    }

    /// <summary>The engine's check on every actor reply: the model can phrase, never decide.</summary>
    public static class ReplyValidator
    {
        public const int MaxReplyChars = 320;
        public const int MaxFacts = 3;

        /// <param name="fallbackLine">Scripted line used when the reply is unsafe or empty.</param>
        public static ValidatedReply Validate(SuspectReply reply, SuspectAsk ask, string fallbackLine)
        {
            var revealable = new HashSet<string>(ask.Revealable.Select(f => f.Id));
            var offeredTopics = new HashSet<string>(ask.Topics.Select(t => t.Id));

            var proposed = (reply.Facts ?? Array.Empty<string>()).Distinct().ToArray();
            var accepted = proposed.Where(revealable.Contains).Take(MaxFacts).ToArray();
            var rejected = proposed.Where(f => !accepted.Contains(f)).ToArray();

            string? topic = null;
            string? rejectedTopic = null;
            if (!string.IsNullOrEmpty(reply.TopicId) && reply.TopicId != SuspectReply.NoTopic)
            {
                if (offeredTopics.Contains(reply.TopicId)) topic = reply.TopicId;
                else rejectedTopic = reply.TopicId;
            }

            var intent = reply.Intent == ReplyIntents.Offtopic || reply.Intent == ReplyIntents.Rude ? reply.Intent : ReplyIntents.Question;
            var mood = SafetyFilter.IsKnownMood(reply.Mood) ? reply.Mood : Moods.Neutral;

            var verdict = SafetyFilter.Check(reply.Reply);
            if (!verdict.Safe)
            {
                // Unsafe or empty text: show a scripted line and trust nothing else the model said.
                return new ValidatedReply
                {
                    Text = fallbackLine,
                    Mood = mood,
                    Intent = intent,
                    RejectedFacts = proposed,
                    RejectedTopic = reply.TopicId == SuspectReply.NoTopic ? null : reply.TopicId,
                    FilteredReason = verdict.Reason,
                };
            }

            return new ValidatedReply
            {
                Text = SafetyFilter.Clamp(reply.Reply.Trim(), MaxReplyChars),
                Facts = accepted,
                TopicId = topic,
                Mood = mood,
                Intent = intent,
                RejectedFacts = rejected,
                RejectedTopic = rejectedTopic,
            };
        }
    }
}
