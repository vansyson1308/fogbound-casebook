#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>What comes next for the player: free cases in order first, a paid chapter only after they are done.</summary>
    public static class Journey
    {
        /// <summary>The player has reached a verdict in this case at least once (solved it, or ran out of attempts).</summary>
        public static bool Closed(SaveData save, string caseId) =>
            save.Cases.TryGetValue(caseId, out var p)
            && (p.VariantsSolved.Count > 0 || p.Status == CaseProgressMapper.StatusName(CaseStatus.Solved) || p.Status == CaseProgressMapper.StatusName(CaseStatus.Unsolved));

        /// <summary>The first case (in the given order) that is still open, or null.</summary>
        public static string? Next(IEnumerable<string> orderedCaseIds, SaveData save) => orderedCaseIds.FirstOrDefault(id => !Closed(save, id));

        /// <summary>Every free case has had its verdict.</summary>
        public static bool ArcComplete(IReadOnlyCollection<string> freeCaseIds, SaveData save) => freeCaseIds.Count > 0 && freeCaseIds.All(id => Closed(save, id));
    }
}
