#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    public enum PlanActionKind { Collect, Ask, Present, Link }

    /// <summary>
    /// One player action. Collect: Target = hotspot. Ask: Suspect + Target = topic. Present: Suspect + Target = card.
    /// Link: Target + Second = the two cards. <see cref="Produces"/> is the card it yields ("" for pure unlocks).
    /// </summary>
    public sealed record PlanAction(PlanActionKind Kind, string Suspect, string Target, string? Second, string Produces);

    /// <summary>
    /// A short chips-only route to a set of target cards, derived backwards from the <see cref="UnlockGraph"/> BFS.
    /// Used by the hint engine (what to nudge next) and by the playthrough tests.
    /// </summary>
    public static class SolutionPlanner
    {
        /// <summary>Actions, in BFS order, that reach every reachable target. Unreachable targets are ignored.</summary>
        public static IReadOnlyList<PlanAction> Plan(CaseData c, string variant, IEnumerable<string> targets)
        {
            var reach = UnlockGraph.Reachable(c, variant);
            var index = new Dictionary<string, int>();
            for (var i = 0; i < reach.Steps.Count; i++) index[reach.Steps[i].Produced] = i;

            var chosen = new SortedDictionary<double, PlanAction>();
            var visited = new HashSet<string>();

            void NeedCard(string id)
            {
                if (!visited.Add(id) || !index.TryGetValue(id, out var i)) return;
                var step = reach.Steps[i];
                switch (step.Kind)
                {
                    case UnlockKind.Report:
                        return;
                    case UnlockKind.Scene:
                        chosen[i] = new PlanAction(PlanActionKind.Collect, "", step.Via, null, id);
                        return;
                    case UnlockKind.Deduction:
                        var d = c.Deduction(id)!;
                        foreach (var p in d.Pair) NeedCard(p);
                        chosen[i] = new PlanAction(PlanActionKind.Link, d.Suspect ?? "", d.Pair[0], d.Pair[1], id);
                        return;
                    case UnlockKind.Trigger:
                        var x = c.Triggers.First(t => t.Id == step.Via);
                        NeedCard(x.Card);
                        chosen[i] = new PlanAction(PlanActionKind.Present, x.Suspect, x.Card, null, id);
                        return;
                    case UnlockKind.Topic:
                        var topic = c.Topic(step.Via)!;
                        if (UnlockGraph.TopicRequirementsMet(topic, r => index.TryGetValue(r, out var ri) && ri < i))
                        {
                            foreach (var r in topic.Requires) NeedCard(r);
                            var any = topic.RequiresAny.Where(index.ContainsKey).OrderBy(r => index[r]).FirstOrDefault();
                            if (any != null) NeedCard(any);
                        }
                        else if (reach.TopicUnlockedBy.TryGetValue(topic.Id, out var triggerId))
                        {
                            var opener = c.Triggers.First(t => t.Id == triggerId);
                            NeedCard(opener.Card);
                            // Opening the topic happens just before the ask (fractional key keeps BFS order).
                            chosen[i - 0.5] = new PlanAction(PlanActionKind.Present, opener.Suspect, opener.Card, null, "");
                        }
                        chosen[i] = new PlanAction(PlanActionKind.Ask, topic.Suspect, topic.Id, null, id);
                        return;
                }
            }

            foreach (var t in targets) NeedCard(t);
            return chosen.Values.ToArray();
        }

        /// <summary>The cards a variant's solution needs: its proof list plus every required fact.</summary>
        public static IEnumerable<string> SolutionTargets(CaseData c, string variant)
        {
            var v = c.Variant(variant);
            var proof = v?.Proof ?? (IReadOnlyList<string>)new string[0];
            var required = c.Facts.Where(f => f.Variants.Contains(variant) && f.Required.Contains(variant)).Select(f => f.Id);
            return proof.Concat(required).Distinct();
        }
    }
}
