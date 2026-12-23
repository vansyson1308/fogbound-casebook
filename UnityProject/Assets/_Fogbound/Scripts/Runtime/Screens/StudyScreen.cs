using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// The Study (GDD §12): the player's room with six décor slots bought with Shillings (Inkwell sits on the last
    /// placed item), the Casebook library of solved cases with Hattie's write-ups, and the achievements list.
    /// </summary>
    public sealed class StudyScreen : ScreenBase
    {
        public const string RoomTab = "room";
        public const string LibraryTab = "library";
        public const string AchievementsTab = "achievements";

        [SerializeField] private Button back;
        [SerializeField] private Button shopButton;
        [SerializeField] private TMP_Text shillings;
        [SerializeField] private TMP_Text titleLine;
        [SerializeField] private Button[] tabs = new Button[3];
        [SerializeField] private GameObject[] panels = new GameObject[3];

        [Header("Room")]
        [SerializeField] private Button[] slots = new Button[6];
        [SerializeField] private RectTransform inkwell;
        [SerializeField] private GameObject shop;
        [SerializeField] private TMP_Text shopTitle;
        [SerializeField] private RectTransform shopList;
        [SerializeField] private RectTransform shopRowTemplate;
        [SerializeField] private Button shopClose;

        [Header("Library")]
        [SerializeField] private RectTransform library;
        [SerializeField] private RectTransform libraryRowTemplate;
        [SerializeField] private TMP_Text libraryEmpty;
        [SerializeField] private GameObject reader;
        [SerializeField] private TMP_Text readerTitle;
        [SerializeField] private TMP_Text readerText;
        [SerializeField] private Button readerClose;

        [Header("Achievements")]
        [SerializeField] private RectTransform achievements;
        [SerializeField] private RectTransform achievementRowTemplate;

        [SerializeField] private Toast toast;

        private string _tab = RoomTab;
        private string _shopSlot;

        public string Tab => _tab;
        public bool ShopOpen => shop.activeSelf;

        protected override void OnBound()
        {
            back.onClick.AddListener(Router.Pop);
            shopButton.onClick.AddListener(() => Router.Push(Context.Screens.shop));
            // A free release has no shop: no button that leads to an empty page.
            shopButton.gameObject.SetActive(Context.Shop.Exists);
            var ids = new[] { RoomTab, LibraryTab, AchievementsTab };
            for (var i = 0; i < tabs.Length; i++)
            {
                var id = ids[i];
                tabs[i].onClick.AddListener(() => Select(id));
            }
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = Study.Slots[i];
                slots[i].onClick.AddListener(() => OpenShop(slot));
            }
            shopClose.onClick.AddListener(() => shop.SetActive(false));
            readerClose.onClick.AddListener(() => reader.SetActive(false));
            shop.SetActive(false);
            reader.SetActive(false);
            Select(RoomTab);
        }

        public void Select(string tab)
        {
            _tab = tab;
            var ids = new[] { RoomTab, LibraryTab, AchievementsTab };
            for (var i = 0; i < panels.Length; i++)
            {
                panels[i].SetActive(ids[i] == tab);
                tabs[i].GetComponent<Image>().color = ids[i] == tab ? Context.Theme.gaslight : Context.Theme.parchment;
            }
            Refresh();
        }

        private void Refresh()
        {
            var save = Context.Save.Current;
            var loc = Context.Loc;
            shillings.text = loc.UiFormat("ui.study.shillings", save.Shillings);
            var title = Progression.TitleFor(save.Xp);
            var next = Progression.NextTitle(save.Xp);
            titleLine.text = next == null
                ? loc.UiFormat("ui.study.titleMax", loc.Ui("ui.rank." + title.Id), save.Xp)
                : loc.UiFormat("ui.study.titleNext", loc.Ui("ui.rank." + title.Id), save.Xp, loc.Ui("ui.rank." + next.Value.next.Id), next.Value.remaining);
            switch (_tab)
            {
                case RoomTab: RefreshRoom(save); break;
                case LibraryTab: RefreshLibrary(save); break;
                default: RefreshAchievements(save); break;
            }
        }

        // ---------- room ----------

        private void RefreshRoom(SaveData save)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                var item = Study.Placed(save, Study.Slots[i]);
                slots[i].GetComponentInChildren<TMP_Text>().text = Context.Loc.UiFormat("ui.study.slotLabel",
                    Context.Loc.Ui("ui.study.slot." + Study.Slots[i]), Context.Loc.Ui("ui.decor." + item.Id));
            }
            var at = Array.IndexOf(Study.Slots.ToArray(), Study.InkwellSlot(save));
            var slotRt = (RectTransform)slots[Math.Max(0, at)].transform;
            inkwell.SetParent(slotRt, false);
            inkwell.anchorMin = inkwell.anchorMax = new Vector2(0.88f, 0.55f);
            inkwell.anchoredPosition = Vector2.zero;
            if (shop.activeSelf && _shopSlot != null) BuildShop(_shopSlot);
        }

        public void OpenShop(string slot)
        {
            _shopSlot = slot;
            shopTitle.text = Context.Loc.Ui("ui.study.slot." + slot);
            BuildShop(slot);
            shop.SetActive(true);
            shop.transform.SetAsLastSibling();
        }

        private void BuildShop(string slot)
        {
            var save = Context.Save.Current;
            var placed = Study.Placed(save, slot);
            UiList.Clear(shopList, shopRowTemplate.gameObject);
            foreach (var item in Study.Shown(save, slot))
            {
                var row = UiList.Add(shopRowTemplate, shopList, item.Id);
                row.Find("Name").GetComponent<TMP_Text>().text = Context.Loc.Ui("ui.decor." + item.Id);
                var owned = Study.Owns(save, item);
                var action = row.Find("Action").GetComponent<Button>();
                var label = action.GetComponentInChildren<TMP_Text>();
                if (item.Id == placed.Id)
                {
                    label.text = Context.Loc.Ui("ui.study.placed");
                    action.interactable = false;
                }
                else if (owned)
                {
                    label.text = Context.Loc.Ui("ui.study.place");
                    action.onClick.AddListener(() => _ = Apply(Study.Place(Context.Save.Current, item.Id), item, "decor_placed"));
                }
                else
                {
                    label.text = Context.Loc.UiFormat("ui.study.buy", item.Price);
                    action.interactable = save.Shillings >= item.Price;
                    action.onClick.AddListener(() => _ = Apply(Study.Buy(Context.Save.Current, item.Id), item, "decor_bought"));
                }
            }
        }

        private async Awaitable Apply(StudyResult result, DecorItem item, string analyticsEvent)
        {
            if (!result.Ok)
            {
                toast.Show(Context.Loc.Ui("ui.study.error." + result.Error.ToString().ToLowerInvariant()));
                return;
            }
            var next = result.Save;
            await Context.Save.Update(_ => next);
            Context.Services.Analytics.Event(analyticsEvent, new Dictionary<string, object> { ["item"] = item.Id, ["price"] = item.Price });
            if (this != null) Refresh();
        }

        // ---------- library ----------

        private void RefreshLibrary(SaveData save)
        {
            UiList.Clear(library, libraryRowTemplate.gameObject);
            var solved = Context.Cases.Index
                .Select(e => (entry: e, progress: save.Cases.TryGetValue(e.Id, out var p) ? p : null))
                .Where(x => x.progress != null && x.progress.VariantsSolved.Count > 0)
                .ToArray();
            libraryEmpty.gameObject.SetActive(solved.Length == 0);
            foreach (var (entry, progress) in solved)
            {
                var data = Context.Cases.Find(entry.Id);
                if (data == null) continue;
                var row = UiList.Add(libraryRowTemplate, library, entry.Id);
                row.Find("Title").GetComponent<TMP_Text>().text = Context.Loc.Get(data.Id, StringKeys.CaseTitle(data.Id), data.Title);
                row.Find("Detail").GetComponent<TMP_Text>().text = Context.Loc.UiFormat("ui.study.libraryDetail",
                    progress.VariantsSolved.Distinct().Count(), data.Variants.Count, progress.Score);
                var badge = row.Find("Badge").GetComponent<Image>();
                badge.sprite = progress.Rank != null ? Context.Art.Get("ui_badge_" + CaseSelectScreen.BadgeName(progress.Rank)) : null;
                badge.enabled = badge.sprite != null;
                var read = row.Find("Read").GetComponent<Button>();
                read.onClick.AddListener(() => _ = OpenReader(data, progress));
                var share = row.Find("Share").GetComponent<Button>();
                share.gameObject.SetActive(Context.Services.Share.Images);
                share.onClick.AddListener(() => _ = ShareCase(data, progress));
            }
        }

        private async Awaitable OpenReader(CaseData data, CaseProgress progress)
        {
            await Context.Loc.Preload(data.Id);
            if (this == null) return;
            readerTitle.text = Context.Loc.Get(data.Id, StringKeys.CaseTitle(data.Id), data.Title);
            var parts = new List<string>();
            if (data.HattieOpener != null) parts.Add(Context.Loc.Get(data.Id, StringKeys.HattieOpener(data.Id), data.HattieOpener));
            foreach (var v in progress.VariantsSolved.Distinct())
            {
                if (!data.Reveal.TryGetValue(v, out var steps)) continue;
                parts.Add(string.Join(" ", steps.Select((s, i) => Context.Loc.Get(data.Id, StringKeys.RevealStep(v, i), s.Text))));
            }
            readerText.text = string.Join("\n\n", parts);
            reader.SetActive(true);
            reader.transform.SetAsLastSibling();
        }

        /// <summary>Share a solved case's card (title, CASE CLOSED, best rank and score — never the culprit).</summary>
        private async Awaitable ShareCase(CaseData data, CaseProgress progress)
        {
            var loc = Context.Loc;
            var title = loc.Get(data.Id, StringKeys.CaseTitle(data.Id), data.Title);
            var png = await ShareCard.Render(Context.Screens.shareCard, Context, title, loc.Ui("ui.share.closed"),
                loc.UiFormat("ui.study.shareNumbers", progress.VariantsSolved.Distinct().Count(), data.Variants.Count, progress.Score),
                progress.Rank ?? Scoring.Rank(progress.Score));
            if (png == null) return;
            _ = Context.Services.Share.Image(png, title);
            Context.Services.Analytics.Event("share", new Dictionary<string, object> { ["type"] = "library_case", ["caseId"] = data.Id });
        }

        // ---------- achievements ----------

        private void RefreshAchievements(SaveData save)
        {
            UiList.Clear(achievements, achievementRowTemplate.gameObject);
            foreach (var id in Core.Achievements.AllFor(Context.ContentFacts()))
            {
                var row = UiList.Add(achievementRowTemplate, achievements, id);
                var have = save.Achievements.Contains(id);
                var perCase = id.StartsWith(Core.Achievements.FullCasebook + "_");
                if (perCase)
                {
                    var caseId = id.Substring(Core.Achievements.FullCasebook.Length + 1);
                    var data = Context.Cases.Find(caseId);
                    var title = data != null ? Context.Loc.Get(caseId, StringKeys.CaseTitle(caseId), data.Title) : caseId;
                    row.Find("Name").GetComponent<TMP_Text>().text = Context.Loc.UiFormat("ui.ach.fullCase", title);
                    row.Find("Desc").GetComponent<TMP_Text>().text = Context.Loc.Ui("ui.ach.fullCase.desc");
                }
                else
                {
                    row.Find("Name").GetComponent<TMP_Text>().text = Context.Loc.Ui("ui.ach." + id);
                    row.Find("Desc").GetComponent<TMP_Text>().text = Context.Loc.Ui("ui.ach." + id + ".desc");
                }
                row.Find("Seal").GetComponent<Image>().color = have ? Color.white : new Color(1, 1, 1, 0.2f);
                row.GetComponent<CanvasGroup>().alpha = have ? 1f : 0.6f;
            }
        }

        public override bool OnBack()
        {
            if (reader.activeSelf)
            {
                reader.SetActive(false);
                return true;
            }
            if (shop.activeSelf)
            {
                shop.SetActive(false);
                return true;
            }
            return false;
        }
    }
}
