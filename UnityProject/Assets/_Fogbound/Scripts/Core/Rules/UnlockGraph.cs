#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    public enum UnlockKind { Report, Scene, Topic, Trigger, Deduction }

    /// <summary>One BFS step: <paramref name="Via"/> (report/hotspot/topic/trigger/deduction id) produced <paramref name="Produced"/>.</summary>
    public sealed record UnlockStep(UnlockKind Kind, string Via, string Produced)
    {
        /// <summary>Same wording as tools/validate_cases.py --verbose.</summary>
        public string Describe() => Kind switch
        {
            UnlockKind.Report => $"report {Produced}",
            UnlockKind.Scene => $"scene {Produced}",
            UnlockKind.Topic => $"topic {Via} -> {Produced}",
            UnlockKind.Trigger => $"trigger {Via} -> {Produced}",
            _ => $"deduction {Produced}",
        };
    }

    /// <param name="Known">Every reachable fact and deduction id.</param>
    /// <param name="Order">The same ids in the order the BFS reached them.</param>
    /// <param name="Log">Human-readable reasons, one per step (validator --verbose format).</param>
    /// <param name="Steps">Structured steps in BFS order (one per produced id).</param>
    /// <param name="TopicUnlockedBy">Topics opened by a trigger rather than their requirements: topic id → trigger id.</param>
    public sealed record UnlockResult(
        IReadOnlyCollection<string> Known,
        IReadOnlyList<string> Order,
        IReadOnlyList<string> Log,
        IReadOnlyList<UnlockStep> Steps,
        IReadOnlyDictionary<string, string> TopicUnlockedBy)
    {
        private readonly HashSet<string> _set = new HashSet<string>(Known);
        public bool Contains(string id) => _set.Contains(id);
    }

    /// <summary>
    /// What a player can reach with chips alone. A faithful port of reach() in tools/validate_cases.py:
    /// reports + scene hotspots → topics (requires = AND, requiresAny = OR, or unlocked by a trigger)
    /// → triggers (presenting a known card) → deductions (both cards known), iterated to a fixed point.
    /// Keep the two in lock-step; the hint system and the safety net rely on it.
    /// </summary>
    public static class UnlockGraph
    {
        public static UnlockResult Reachable(CaseData c, string variant)
        {
            var facts = new HashSet<string>(c.Facts.Where(f => f.Variants.Contains(variant)).Select(f => f.Id));
            var topics = c.Topics.Where(t => t.Variants.Contains(variant)).ToArray();
            var triggers = c.Triggers.Where(t => t.Variants.Contains(variant)).ToArray();
            var deductions = c.Deductions.Where(d => d.Variants.Contains(variant)).ToArray();

            var known = new HashSet<string>();
            var order = new List<string>();
            var steps = new List<UnlockStep>();
            var unlockedBy = new Dictionary<string, string>();

            void Add(UnlockKind kind, string via, string id)
            {
                known.Add(id);
                order.Add(id);
                steps.Add(new UnlockStep(kind, via, id));
            }

            foreach (var fid in c.Reports)
                if (facts.Contains(fid) && !known.Contains(fid)) Add(UnlockKind.Report, fid, fid);
            foreach (var h in c.Scenes.SelectMany(s => s.Hotspots))
                if (h.Fact != null && facts.Contains(h.Fact) && !known.Contains(h.Fact)) Add(UnlockKind.Scene, h.Id, h.Fact);

            var changed = true;
            while (changed)
            {
                changed = false;
                foreach (var t in topics)
                {
                    if (!unlockedBy.ContainsKey(t.Id) && !TopicRequirementsMet(t, known.Contains)) continue;
                    foreach (var f in t.Reveals.For(variant).Concat(t.RevealsOnRepeat.For(variant)))
                    {
                        if (!facts.Contains(f) || known.Contains(f)) continue;
                        Add(UnlockKind.Topic, t.Id, f);
                        changed = true;
                    }
                }
                foreach (var x in triggers)
                {
                    if (!known.Contains(x.Card)) continue;
                    foreach (var f in x.Reveals.For(variant))
                    {
                        if (!facts.Contains(f) || known.Contains(f)) continue;
                        Add(UnlockKind.Trigger, x.Id, f);
                        changed = true;
                    }
                    foreach (var tid in x.UnlocksTopics)
                    {
                        if (unlockedBy.ContainsKey(tid)) continue;
                        unlockedBy[tid] = x.Id;
                        changed = true;
                    }
                }
                foreach (var d in deductions)
                {
                    if (known.Contains(d.Id) || !d.Pair.All(known.Contains)) continue;
                    Add(UnlockKind.Deduction, d.Id, d.Id);
                    changed = true;
                }
            }
            return new UnlockResult(known, order, steps.Select(s => s.Describe()).ToArray(), steps, unlockedBy);
        }

        /// <summary>requires = all known (AND); requiresAny = at least one known (OR) when present.</summary>
        public static bool TopicRequirementsMet(TopicData t, System.Func<string, bool> isKnown) =>
            t.Requires.All(isKnown) && (t.RequiresAny.Count == 0 || t.RequiresAny.Any(isKnown));
    }
}
