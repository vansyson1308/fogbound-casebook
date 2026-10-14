#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// Builds the request for the actor (Design Bible §5.5): only what this suspect may say right now. Cover stories
    /// come from <see cref="SuspectData.CoverStoryForModel"/>; the culprit's true account is never included.
    /// </summary>
    public static class PromptBuilder
    {
        public const int HistoryLength = 6;

        public static SuspectAsk Build(CaseData c, CaseState state, string suspectId, string line, string lang,
            IReadOnlyList<TopicData> availableTopics)
        {
            var suspect = c.Suspect(suspectId) ?? throw new System.ArgumentException($"Unknown suspect '{suspectId}'.", nameof(suspectId));
            var v = state.Variant;
            var revealable = availableTopics
                .SelectMany(t => t.Reveals.For(v).Concat(t.RevealsOnRepeat.For(v)))
                .Distinct()
                .Select(c.Fact)
                .Where(f => f != null && f.Variants.Contains(v))
                .Select(f => new FactRef(f!.Id, f.TextFor(v)))
                .ToArray();

            var history = state.TranscriptOf(suspectId)
                .Where(e => e.QuestionText != null)
                .Select(e => new Exchange(e.QuestionText!, e.AnswerText))
                .Reverse().Take(HistoryLength).Reverse()
                .ToArray();

            return new SuspectAsk
            {
                Name = suspect.Name,
                Age = suspect.Age,
                Role = suspect.Role,
                Personality = suspect.Personality,
                SpeechStyle = suspect.SpeechStyle,
                CaseSummaryPublic = c.Public.Summary,
                FallbackLines = suspect.FallbackLines,
                CaseId = c.Id,
                Variant = v,
                SuspectId = suspectId,
                Lang = lang,
                Patience = state.PatienceOf(suspectId),
                Pressure = state.PressureOf(suspectId),
                Revealable = revealable,
                Topics = availableTopics.Select(t => new TopicRef(t.Id, t.Label)).ToArray(),
                CoverStory = PerVariant.Get(suspect.CoverStoryForModel, v) ?? "",
                Tells = PerVariant.Get(suspect.Tells, v),
                Deflect = suspect.DeflectTopics,
                History = history,
                Line = line,
            };
        }
    }
}
