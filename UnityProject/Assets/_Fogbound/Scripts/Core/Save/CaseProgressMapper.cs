#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>Maps the engine snapshot to the save record and back. Round-trip is lossless (tested).</summary>
    public static class CaseProgressMapper
    {
        public static CaseProgress ToProgress(CaseState s, CaseProgress? previous = null, IReadOnlyList<string>? tutorialShown = null)
        {
            var solvedVariants = previous?.VariantsSolved ?? Array.Empty<string>();
            if (s.Status == CaseStatus.Solved && !solvedVariants.Contains(s.Variant)) solvedVariants = solvedVariants.Append(s.Variant).ToArray();
            return new CaseProgress
            {
                Variant = s.Variant,
                Cards = s.Cards,
                Questions = s.Questions,
                Patience = s.Patience,
                Pressure = s.Pressure,
                Attempts = s.Attempts,
                TeaUsed = s.TeaUsed,
                Hints = s.Hints,
                Solved = s.Status == CaseStatus.Solved,
                Score = s.Score,
                Rank = s.Rank,
                VariantsSolved = solvedVariants,
                Status = StatusName(s.Status),
                NewCards = s.NewCards,
                Starred = s.Starred,
                Visited = s.VisitedHotspots,
                Broken = s.Broken,
                Locked = s.Locked,
                Moods = s.SuspectMoods,
                TopicAsks = s.TopicAsks,
                UnlockedTopics = s.UnlockedTopics,
                FiredTriggers = s.FiredTriggers,
                Confronted = s.Confronted,
                FailedLinks = s.FailedLinks,
                Rescues = s.Rescues,
                RescuedFacts = s.RescuedFacts,
                Transcript = s.Transcript,
                TutorialShown = tutorialShown ?? previous?.TutorialShown ?? Array.Empty<string>(),
            };
        }

        public static CaseState ToState(string caseId, CaseProgress p) => new CaseState
        {
            CaseId = caseId,
            Variant = p.Variant,
            Status = ParseStatus(p.Status, p.Solved),
            Cards = p.Cards,
            NewCards = p.NewCards,
            Starred = p.Starred,
            VisitedHotspots = p.Visited,
            Patience = p.Patience,
            Pressure = p.Pressure,
            Broken = p.Broken,
            Locked = p.Locked,
            SuspectMoods = p.Moods,
            TopicAsks = p.TopicAsks,
            UnlockedTopics = p.UnlockedTopics,
            FiredTriggers = p.FiredTriggers,
            Confronted = p.Confronted,
            Questions = p.Questions,
            FailedLinks = p.FailedLinks,
            Hints = p.Hints,
            TeaUsed = p.TeaUsed,
            Rescues = p.Rescues,
            RescuedFacts = p.RescuedFacts,
            Attempts = p.Attempts,
            Score = p.Score,
            Rank = p.Rank,
            Transcript = p.Transcript,
        };

        public static string StatusName(CaseStatus s) => s switch
        {
            CaseStatus.Solved => "solved",
            CaseStatus.Unsolved => "unsolved",
            _ => "inProgress",
        };

        private static CaseStatus ParseStatus(string? name, bool solved) => name switch
        {
            "solved" => CaseStatus.Solved,
            "unsolved" => CaseStatus.Unsolved,
            _ => solved ? CaseStatus.Solved : CaseStatus.InProgress,
        };
    }
}
