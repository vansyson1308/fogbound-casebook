#nullable enable
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>What the next hint is about.</summary>
    public sealed record HintTarget(HintKind Kind, PlanAction? Action, DeductionData? Deduction);

    /// <summary>
    /// Hattie's hints (GDD §5.6). The target is, in order: a deduction the player can already make (proof first),
    /// else the first step of the chips-only solution that the player hasn't taken yet, else "time to accuse".
    /// </summary>
    public static class HintEngine
    {
        public static HintTarget Next(CaseData c, CaseState s)
        {
            var v = s.Variant;
            var proof = c.Variant(v)?.Proof ?? new string[0];
            var makeable = MakeableDeductions(c, s).OrderBy(d => proof.Contains(d.Id) ? 0 : 1).FirstOrDefault();
            if (makeable != null) return new HintTarget(HintKind.Pair, null, makeable);

            var plan = SolutionPlanner.Plan(c, v, SolutionPlanner.SolutionTargets(c, v));
            foreach (var a in plan)
            {
                if (IsDone(c, s, a)) continue;
                if ((a.Kind == PlanActionKind.Ask || a.Kind == PlanActionKind.Present) && s.IsLocked(a.Suspect)) continue;
                // A pair the player cannot pin yet (a card is still out of reach) is no help.
                if (a.Kind == PlanActionKind.Link && !(s.Knows(a.Target) && a.Second != null && s.Knows(a.Second))) continue;
                return a.Kind switch
                {
                    PlanActionKind.Collect => new HintTarget(HintKind.Scene, a, null),
                    PlanActionKind.Ask => new HintTarget(HintKind.Topic, a, null),
                    PlanActionKind.Present => new HintTarget(HintKind.Present, a, null),
                    _ => new HintTarget(HintKind.Pair, a, c.Deduction(a.Produces)),
                };
            }
            return new HintTarget(HintKind.Done, null, null);
        }

        /// <summary>Hattie's inner voice: some valid deduction can be made from cards already in the Casebook.</summary>
        public static bool Hunch(CaseData c, CaseState s) => MakeableDeductions(c, s).Any();

        public static System.Collections.Generic.IEnumerable<DeductionData> MakeableDeductions(CaseData c, CaseState s) =>
            c.Deductions.Where(d => d.Variants.Contains(s.Variant) && !s.Knows(d.Id) && d.Pair.All(s.Knows));

        private static bool IsDone(CaseData c, CaseState s, PlanAction a)
        {
            if (a.Produces.Length > 0) return s.Knows(a.Produces);
            // A present that only opens a topic: done once that trigger has fired.
            var trigger = c.Triggers.FirstOrDefault(x => x.Suspect == a.Suspect && x.Card == a.Target && x.Variants.Contains(s.Variant));
            return trigger == null || s.FiredTriggers.Contains(trigger.Id);
        }
    }
}
