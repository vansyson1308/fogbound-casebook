#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Fogbound.Core
{
    public enum FindingLevel { Ok, Warn, Fail }

    public sealed record Finding(FindingLevel Level, string Message)
    {
        public override string ToString() => $"[{Level.ToString().ToLowerInvariant(),-4}] {Message}";
    }

    /// <summary>
    /// The checks of tools/validate_cases.py, run through Core (Editor menu Fogbound/Validate Cases, tests).
    /// Keep message wording aligned with the Python script so both outputs can be diffed.
    /// </summary>
    public static class CaseValidator
    {
        /// <param name="stringTables">language → flat string table, or null when that language has no table for this case.
        /// Pass null to skip the clue-token check.</param>
        public static IReadOnlyList<Finding> Validate(CaseData c, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>?>? stringTables = null)
        {
            var findings = new List<Finding>();
            void Add(FindingLevel level, string msg) => findings.Add(new Finding(level, msg));
            var cid = c.Id;

            CheckUnique(cid, "fact", c.Facts.Select(f => f.Id), Add);
            CheckUnique(cid, "deduction", c.Deductions.Select(d => d.Id), Add);
            CheckUnique(cid, "topic", c.Topics.Select(t => t.Id), Add);

            var suspects = new HashSet<string>(c.Suspects.Select(s => s.Id));
            var cardIds = new HashSet<string>(c.Facts.Select(f => f.Id).Concat(c.Deductions.Select(d => d.Id)));
            var topicIds = new HashSet<string>(c.Topics.Select(t => t.Id));
            var motives = new HashSet<string>(c.Accusation.Motives.Select(m => m.Id));
            var methods = new HashSet<string>(c.Accusation.Methods.Select(m => m.Id));

            CheckReferences(c, suspects, cardIds, topicIds, Add);
            foreach (var v in c.Variants) CheckVariant(c, v, suspects, cardIds, motives, methods, Add);
            if (stringTables != null) CheckStrings(c, stringTables, Add);
            return findings;
        }

        private static void CheckUnique(string cid, string name, IEnumerable<string> ids, Action<FindingLevel, string> add)
        {
            var dup = ids.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key).OrderBy(i => i, StringComparer.Ordinal).ToArray();
            add(dup.Length > 0 ? FindingLevel.Fail : FindingLevel.Ok,
                $"{cid}: {name} ids unique" + (dup.Length > 0 ? $" — duplicates [{string.Join(", ", dup)}]" : ""));
        }

        private static void CheckReferences(CaseData c, HashSet<string> suspects, HashSet<string> cardIds, HashSet<string> topicIds, Action<FindingLevel, string> add)
        {
            var cid = c.Id;
            foreach (var s in c.Scenes)
            {
                foreach (var h in s.Hotspots)
                {
                    var sh = h.Shape;
                    var inside = sh.X >= 0 && sh.X <= 1 && sh.Y >= 0 && sh.Y <= 1 && sh.W > 0 && sh.W <= 1 && sh.H > 0 && sh.H <= 1
                                 && sh.X + sh.W <= 1.001 && sh.Y + sh.H <= 1.001;
                    if (!inside) add(FindingLevel.Fail, $"{cid}: hotspot {h.Id} shape out of 0..1");
                    if (h.Fact != null && !cardIds.Contains(h.Fact)) add(FindingLevel.Fail, $"{cid}: hotspot {h.Id} references unknown fact {h.Fact}");
                    if (h.Placeholder) add(FindingLevel.Warn, $"{cid}: hotspot {s.Id}/{h.Id} has placeholder coordinates (use the Editor hotspot tool)");
                }
            }
            foreach (var t in c.Topics)
            {
                if (!suspects.Contains(t.Suspect)) add(FindingLevel.Fail, $"{cid}: topic {t.Id} unknown suspect {t.Suspect}");
                foreach (var r in t.Requires.Concat(t.RequiresAny))
                    if (!cardIds.Contains(r)) add(FindingLevel.Fail, $"{cid}: topic {t.Id} requires unknown card {r}");
            }
            foreach (var x in c.Triggers)
            {
                if (!suspects.Contains(x.Suspect)) add(FindingLevel.Fail, $"{cid}: trigger {x.Id} unknown suspect");
                if (!cardIds.Contains(x.Card)) add(FindingLevel.Fail, $"{cid}: trigger {x.Id} unknown card {x.Card}");
                foreach (var tid in x.UnlocksTopics)
                    if (!topicIds.Contains(tid)) add(FindingLevel.Fail, $"{cid}: trigger {x.Id} unlocks unknown topic {tid}");
            }
            foreach (var d in c.Deductions)
            {
                foreach (var p in d.Pair)
                    if (!cardIds.Contains(p)) add(FindingLevel.Fail, $"{cid}: deduction {d.Id} pairs unknown card {p}");
                if (d.Suspect != null && !suspects.Contains(d.Suspect)) add(FindingLevel.Fail, $"{cid}: deduction {d.Id} unknown suspect");
            }
        }

        private static void CheckVariant(CaseData c, VariantData variant, HashSet<string> suspects, HashSet<string> cardIds,
            HashSet<string> motives, HashSet<string> methods, Action<FindingLevel, string> add)
        {
            var cid = c.Id;
            var v = variant.Id;
            var culprit = variant.Culprit;
            if (!suspects.Contains(culprit))
            {
                add(FindingLevel.Fail, $"{cid}/{v}: culprit {culprit} is not a suspect");
                return;
            }
            if (!motives.Contains(variant.Motive)) add(FindingLevel.Fail, $"{cid}/{v}: motive {variant.Motive} not in accusation.motives");
            if (!methods.Contains(variant.Method)) add(FindingLevel.Fail, $"{cid}/{v}: method {variant.Method} not in accusation.methods");
            if (variant.Proof.Count < 2) add(FindingLevel.Fail, $"{cid}/{v}: proof needs >= 2 items");

            var reach = UnlockGraph.Reachable(c, v);
            var missing = variant.Proof.Where(p => !reach.Contains(p)).ToArray();
            add(missing.Length > 0 ? FindingLevel.Fail : FindingLevel.Ok,
                $"{cid}/{v}: all proof reachable via chips+scene+board" +
                (missing.Length > 0 ? $" — unreachable [{string.Join(", ", missing)}]" : $" ({reach.Known.Count} cards reachable)"));

            foreach (var f in c.Facts)
                if (f.Required.Contains(v) && f.Variants.Contains(v) && !reach.Contains(f.Id))
                    add(FindingLevel.Fail, $"{cid}/{v}: required fact {f.Id} unreachable");

            var culpritDeds = c.Deductions.Count(d => d.Variants.Contains(v) && d.Suspect == culprit);
            add(culpritDeds > 0 ? FindingLevel.Ok : FindingLevel.Fail, $"{cid}/{v}: culprit {culprit} has {culpritDeds} breaking deduction(s)");

            var bad = c.Deductions.Where(d => d.Variants.Contains(v) && d.Suspect != null && d.Suspect != culprit).Select(d => d.Id).ToArray();
            add(bad.Length > 0 ? FindingLevel.Fail : FindingLevel.Ok,
                $"{cid}/{v}: no deduction incriminates an innocent" + (bad.Length > 0 ? $" — [{string.Join(", ", bad)}]" : ""));

            var pressure = c.Triggers.Where(x => x.Variants.Contains(v) && x.Suspect == culprit && reach.Contains(x.Card)).Sum(x => x.Pressure);
            add(pressure >= 3 ? FindingLevel.Ok : FindingLevel.Warn, $"{cid}/{v}: culprit reachable Pressure = {pressure} (need 3 to break)");

            foreach (var s in c.Suspects)
                if (s.Id != culprit && s.BreakLine != null && s.BreakLine.Count > 0 && !s.BreakLine.ContainsKey(v))
                    add(FindingLevel.Warn, $"{cid}/{v}: suspect {s.Id} has no breakLine for this variant");

            if (c.Reveal.TryGetValue(v, out var steps))
            {
                for (var i = 0; i < steps.Count; i++)
                {
                    foreach (var card in steps[i].Cards)
                    {
                        if (!cardIds.Contains(card)) add(FindingLevel.Fail, $"{cid}/{v}: reveal step {i} references unknown card {card}");
                        else if (!reach.Contains(card)) add(FindingLevel.Warn, $"{cid}/{v}: reveal step {i} card {card} is not reachable in this variant");
                    }
                }
            }
        }

        private static void CheckStrings(CaseData c, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>?> tables, Action<FindingLevel, string> add)
        {
            var cid = c.Id;
            foreach (var lang in tables.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                var table = tables[lang];
                if (table == null)
                {
                    add(lang == "en" ? FindingLevel.Fail : FindingLevel.Warn, $"{cid}: no {lang} string table for {cid}");
                    continue;
                }
                var seen = new HashSet<string>();
                foreach (var f in c.Facts)
                {
                    foreach (var variant in c.Variants)
                    {
                        var v = variant.Id;
                        if (!f.Variants.Contains(v)) continue;
                        var keyCard = StringKeys.FactCard(f, v);
                        var keyText = StringKeys.FactText(f, v);
                        foreach (var key in new[] { keyCard, keyText })
                        {
                            if (!table.TryGetValue(key, out var value))
                            {
                                add(FindingLevel.Fail, $"{cid}: {lang} missing string {key}");
                                continue;
                            }
                            if (key != keyCard) continue; // clue tokens are checked on the card (what the player reasons with)
                            var lower = value.ToLower(CultureInfo.InvariantCulture);
                            var lost = f.TokensFor(v)
                                .Where(t => !t.Split('|').Any(alt => lower.Contains(alt.ToLower(CultureInfo.InvariantCulture))))
                                .ToArray();
                            if (lost.Length > 0 && seen.Add(key))
                                add(FindingLevel.Fail, $"{cid}: {lang} string {key} lost clue token(s) [{string.Join(", ", lost)}]");
                        }
                    }
                }
            }
        }

        public static int Count(IEnumerable<Finding> findings, FindingLevel level) => findings.Count(f => f.Level == level);
    }
}
