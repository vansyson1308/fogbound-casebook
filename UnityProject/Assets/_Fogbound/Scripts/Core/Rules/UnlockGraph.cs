#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <param name="Known">Every reachable fact and deduction id.</param>
    /// <param name="Order">The same ids in the order the BFS reached them.</param>
    /// <param name="Log">Human-readable reasons, one per step (validator --verbose format).</param>
    public sealed record UnlockResult(IReadOnlyCollection<string> Known, IReadOnlyList<string> Order, IReadOnlyList<string> Log)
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
            var log = new List<string>();

            void Add(string id, string why)
            {
                if (known.Add(id)) order.Add(id);
                log.Add(why);
            }

            foreach (var fid in c.Reports)
                if (facts.Contains(fid) && !known.Contains(fid)) Add(fid, $"report {fid}");
            foreach (var h in c.Scenes.SelectMany(s => s.Hotspots))
                if (h.Fact != null && facts.Contains(h.Fact) && !known.Contains(h.Fact)) Add(h.Fact, $"scene {h.Fact}");

            var unlockedTopics = new HashSet<string>();
            var changed = true;
            while (changed)
            {
                changed = false;
                foreach (var t in topics)
                {
                    var reqOk = t.Requires.All(known.Contains);
                    var anyOk = t.RequiresAny.Count == 0 || t.RequiresAny.Any(known.Contains);
                    if (!unlockedTopics.Contains(t.Id) && !(reqOk && anyOk)) continue;
                    foreach (var f in t.Reveals.For(variant).Concat(t.RevealsOnRepeat.For(variant)))
                    {
                        if (!facts.Contains(f) || known.Contains(f)) continue;
                        Add(f, $"topic {t.Id} -> {f}");
                        changed = true;
                    }
                }
                foreach (var x in triggers)
                {
                    if (!known.Contains(x.Card)) continue;
                    foreach (var f in x.Reveals.For(variant))
                    {
                        if (!facts.Contains(f) || known.Contains(f)) continue;
                        Add(f, $"trigger {x.Id} -> {f}");
                        changed = true;
                    }
                    foreach (var tid in x.UnlocksTopics)
                        if (unlockedTopics.Add(tid)) changed = true;
                }
                foreach (var d in deductions)
                {
                    if (known.Contains(d.Id) || !d.Pair.All(known.Contains)) continue;
                    Add(d.Id, $"deduction {d.Id}");
                    changed = true;
                }
            }
            return new UnlockResult(known, order, log);
        }
    }
}
