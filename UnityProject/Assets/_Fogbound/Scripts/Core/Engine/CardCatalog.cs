#nullable enable
using System.Linq;

namespace Fogbound.Core
{
    public static class CardTypes
    {
        public const string Evidence = FactTypes.Evidence;
        public const string Testimony = FactTypes.Testimony;
        public const string Report = FactTypes.Report;
        public const string Deduction = "deduction";
    }

    /// <summary>Everything a card view needs. Text is EN fallback; <see cref="TextKey"/> is the case-table key.</summary>
    public sealed record CardInfo(
        string Id, string Type, string TextKey, string Text, string? Icon, string? Suspect, bool Rescued, bool Herring);

    /// <summary>Resolves card ids (facts, deductions, synthetic report cards) to display data for a variant.</summary>
    public static class CardCatalog
    {
        public const string BrokenCardKey = "ui.card.broken";

        public static CardInfo? Describe(CaseData c, CaseState s, string id)
        {
            var v = s.Variant;
            var fact = c.Fact(id);
            if (fact != null)
            {
                var rescued = s.RescuedFacts.Contains(id);
                var type = rescued ? CardTypes.Report : fact.Type;
                var suspect = fact.Type == FactTypes.Testimony ? fact.Source : null;
                return new CardInfo(id, type, StringKeys.FactCard(fact, v), fact.CardFor(v), fact.IconFor(v), suspect, rescued, fact.Herring);
            }
            var d = c.Deduction(id);
            if (d != null)
                return new CardInfo(id, CardTypes.Deduction, StringKeys.DeductionResult(id), d.Result, null, d.Suspect, false, false);
            if (CaseState.IsBrokenCard(id))
            {
                var suspect = CaseState.SuspectOfBrokenCard(id);
                var name = c.Suspect(suspect)?.Name ?? suspect;
                return new CardInfo(id, CardTypes.Report, BrokenCardKey, $"{name}'s story has collapsed.", null, suspect, false, false);
            }
            return null;
        }

        /// <summary>Evidence hotspots whose fact exists in this variant ("Clues found x/y").</summary>
        public static int CluesTotal(CaseData c, string variant) =>
            c.Scenes.SelectMany(sc => sc.Hotspots)
                .Count(h => h.Kind == HotspotKinds.Evidence && h.Fact != null && (c.Fact(h.Fact)?.Variants.Contains(variant) ?? false));

        public static int CluesFound(CaseData c, CaseState s) =>
            c.Scenes.SelectMany(sc => sc.Hotspots)
                .Count(h => h.Kind == HotspotKinds.Evidence && h.Fact != null && s.Knows(h.Fact));
    }
}
