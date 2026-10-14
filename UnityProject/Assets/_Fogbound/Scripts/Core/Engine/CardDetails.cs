#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    public enum CardSource { Scene, Suspect, Report, Deduction }

    /// <summary>
    /// The Casebook card detail (Design Bible §2.4): where the card came from, who it concerns, and the deductions it is
    /// part of. Only deductions the player has made are listed — the detail view never hints at unmade ones.
    /// </summary>
    public sealed record CardDetail(
        CardInfo Card,
        CardSource Source,
        string? SceneId,
        string? Suspect,
        IReadOnlyList<string> MadeDeductions,
        IReadOnlyList<string> Pair,
        bool Presentable);

    public static class CardDetails
    {
        public static CardDetail? For(CaseData c, CaseState s, string cardId)
        {
            var info = CardCatalog.Describe(c, s, cardId);
            if (info == null || !s.Knows(cardId)) return null;

            var made = c.Deductions
                .Where(d => d.Pair.Contains(cardId) && s.Knows(d.Id))
                .Select(d => d.Id)
                .ToList();
            var deduction = c.Deduction(cardId);
            var pair = deduction?.Pair ?? new List<string>();
            var fact = c.Fact(cardId);

            CardSource source;
            string? scene = null;
            if (deduction != null) source = CardSource.Deduction;
            else if (info.Type == CardTypes.Report) source = CardSource.Report;
            else if (fact != null && fact.Type == FactTypes.Testimony) source = CardSource.Suspect;
            else
            {
                source = CardSource.Scene;
                scene = fact == null ? null : c.Scenes.FirstOrDefault(sc => sc.Hotspots.Any(h => h.Id == fact.Source || h.Fact == fact.Id))?.Id;
            }

            // Every card can be shown to a suspect (unmatched cards are deflected by the engine); the button just
            // needs someone still talking.
            var presentable = s.Status == CaseStatus.InProgress && c.Suspects.Any(x => !s.IsLocked(x.Id));
            return new CardDetail(info, source, scene, info.Suspect, made, pair, presentable);
        }
    }
}
