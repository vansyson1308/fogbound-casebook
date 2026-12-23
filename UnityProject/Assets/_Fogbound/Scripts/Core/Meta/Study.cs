#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// A décor item for one Study slot. Name key: "ui.decor.&lt;id&gt;"; art id: "decor_&lt;id&gt;". Items with a
    /// <paramref name="Set"/> come only with that store product (never with Shillings).
    /// </summary>
    public sealed record DecorItem(string Id, string Slot, int Price, string? Set = null)
    {
        public bool Premium => Set != null;
    }

    public enum StudyError { None, UnknownItem, NotOwned, AlreadyOwned, NotEnoughShillings, PremiumOnly }

    public sealed record StudyResult(SaveData Save, StudyError Error)
    {
        public bool Ok => Error == StudyError.None;
    }

    /// <summary>
    /// The Study hub (GDD §12): six décor slots, a basic set bought with Shillings, Inkwell on the last placed item.
    /// Purely cosmetic; never touches case state.
    /// </summary>
    public static class Study
    {
        public static readonly IReadOnlyList<string> Slots = new[] { "desk", "wall", "shelf", "rug", "window", "fireplace" };

        // DECISION: basic set = one free starter + two buyable items per slot; prices sized so Chapter 1 (≈ 25 Shillings
        // per variant) plus dailies furnish the room over ~2 weeks. Art ids decor_<id> are placeholders until art lands.
        public static readonly IReadOnlyList<DecorItem> Catalog = new[]
        {
            new DecorItem("desk_plain", "desk", 0), new DecorItem("desk_oak", "desk", 30), new DecorItem("desk_bureau", "desk", 60),
            new DecorItem("wall_map", "wall", 0), new DecorItem("wall_board", "wall", 25), new DecorItem("wall_portrait", "wall", 50),
            new DecorItem("shelf_books", "shelf", 0), new DecorItem("shelf_curios", "shelf", 25), new DecorItem("shelf_clocks", "shelf", 45),
            new DecorItem("rug_rag", "rug", 0), new DecorItem("rug_persian", "rug", 35), new DecorItem("rug_tartan", "rug", 20),
            new DecorItem("window_plain", "window", 0), new DecorItem("window_lace", "window", 15), new DecorItem("window_stained", "window", 55),
            new DecorItem("fire_coal", "fireplace", 0), new DecorItem("fire_kettle", "fireplace", 20), new DecorItem("fire_screen", "fireplace", 40),
            // Store set "decor_gaslight".
            new DecorItem("desk_brass", "desk", 0, "gaslight"), new DecorItem("wall_gaslamp", "wall", 0, "gaslight"),
            new DecorItem("fire_marble", "fireplace", 0, "gaslight"),
        };

        public static DecorItem? Item(string id) => Catalog.FirstOrDefault(i => i.Id == id);

        public static IEnumerable<DecorItem> ForSlot(string slot) => Catalog.Where(i => i.Slot == slot);

        /// <summary>
        /// What the Study shows for a slot. A piece of a store set appears only to its owners, or while the set is on sale:
        /// otherwise it would read "0 shillings" and then point to a shop that does not have it.
        /// </summary>
        public static IEnumerable<DecorItem> Shown(SaveData save, string slot) => ForSlot(slot).Where(i =>
            !i.Premium || Owns(save, i) || StoreCatalog.Products.Any(p => p.Kind == ProductKind.Decor && p.Grant == i.Set && p.OnSale));

        public static bool Owns(SaveData save, DecorItem item) => (item.Price == 0 && !item.Premium) || save.DecorOwned.Contains(item.Id);

        /// <summary>Placed item per slot (the free starter until the player chooses).</summary>
        public static DecorItem Placed(SaveData save, string slot) =>
            (save.Decor.TryGetValue(slot, out var id) ? Item(id) : null) ?? ForSlot(slot).First(i => i.Price == 0 && !i.Premium);

        public static StudyResult Buy(SaveData save, string itemId)
        {
            var item = Item(itemId);
            if (item == null) return new StudyResult(save, StudyError.UnknownItem);
            if (Owns(save, item)) return new StudyResult(save, StudyError.AlreadyOwned);
            if (item.Premium) return new StudyResult(save, StudyError.PremiumOnly);
            if (save.Shillings < item.Price) return new StudyResult(save, StudyError.NotEnoughShillings);
            return new StudyResult(save with
            {
                Shillings = save.Shillings - item.Price,
                DecorOwned = save.DecorOwned.Append(item.Id).ToArray(),
            }, StudyError.None);
        }

        /// <summary>Places an owned item; Inkwell moves to this slot.</summary>
        public static StudyResult Place(SaveData save, string itemId)
        {
            var item = Item(itemId);
            if (item == null) return new StudyResult(save, StudyError.UnknownItem);
            if (!Owns(save, item)) return new StudyResult(save, StudyError.NotOwned);
            var decor = new Dictionary<string, string>(save.Decor) { [item.Slot] = item.Id };
            return new StudyResult(save with { Decor = decor, LastPlacedSlot = item.Slot }, StudyError.None);
        }

        /// <summary>Where Inkwell sits: the last placed slot, else the desk.</summary>
        public static string InkwellSlot(SaveData save) =>
            save.LastPlacedSlot != null && Slots.Contains(save.LastPlacedSlot) ? save.LastPlacedSlot : Slots[0];
    }
}
