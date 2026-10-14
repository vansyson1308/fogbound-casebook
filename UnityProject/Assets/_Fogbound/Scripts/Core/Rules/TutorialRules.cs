#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>UI facts the engine can't see, for tutorial conditions.</summary>
    public sealed record TutorialContext(bool CaseOpened, bool SuspectOpened);

    /// <summary>
    /// Case 1 tutorial beats (GDD §9.10). Conditions in content: "case_open", "cards&gt;=N" (cards the player found,
    /// reports excluded), "first_suspect_open", "has:a,b", "any_culprit_deduction".
    /// </summary>
    public static class TutorialRules
    {
        /// <summary>The first beat (JSON order) not shown yet whose condition holds, or null.</summary>
        public static TutorialBeat? Next(CaseData c, CaseState s, IReadOnlyCollection<string> shown, TutorialContext ctx) =>
            c.TutorialBeats.FirstOrDefault(b => !shown.Contains(b.Id) && Holds(c, s, b.When, ctx));

        public static bool Holds(CaseData c, CaseState s, string when, TutorialContext ctx)
        {
            if (when == "case_open") return ctx.CaseOpened;
            if (when == "first_suspect_open") return ctx.SuspectOpened;
            if (when == "any_culprit_deduction") return CulpritDeductionMade(c, s);
            if (when.StartsWith("cards>=") && int.TryParse(when.Substring(7), out var n)) return FoundCards(c, s) >= n;
            if (when.StartsWith("has:")) return when.Substring(4).Split(',').All(id => s.Knows(id.Trim()));
            return false;
        }

        /// <summary>Cards the player found themselves (Gully's opening reports don't count).</summary>
        public static int FoundCards(CaseData c, CaseState s) => s.Cards.Count(id => !c.Reports.Contains(id));

        public static bool CulpritDeductionMade(CaseData c, CaseState s)
        {
            var culprit = c.Variant(s.Variant)?.Culprit;
            return c.Deductions.Any(d => d.Suspect != null && d.Suspect == culprit && s.Knows(d.Id));
        }
    }
}
