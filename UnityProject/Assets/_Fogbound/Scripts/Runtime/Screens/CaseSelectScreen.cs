using System;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Chapter map: one door per case (others locked), solved stamp and rank badge; then one door per pack case —
    /// locked (opens the shop), downloadable (installs with progress) or ready.
    /// </summary>
    public sealed class CaseSelectScreen : ScreenBase
    {
        public const int CasesPerChapter = 3;

        [SerializeField] private RectTransform doors;
        [SerializeField] private Button doorTemplate;
        [SerializeField] private Button back;

        protected override void OnBound()
        {
            back.onClick.AddListener(Router.Pop);
            Rebuild();
        }

        public override void Show()
        {
            base.Show();
            if (Context != null) Rebuild();
        }

        private void Rebuild()
        {
            UiList.Clear(doors, doorTemplate.gameObject);
            var chapter = Context.Cases.Index.Where(e => e.Chapter == 1).ToList();
            for (var order = 1; order <= CasesPerChapter; order++)
            {
                var entry = chapter.FirstOrDefault(e => e.Order == order);
                var door = UiList.Add(doorTemplate, doors, entry?.Id ?? $"locked_{order}");
                var number = Text(door, "Number");
                var title = Text(door, "Title");
                var status = Text(door, "Status");
                var badge = door.transform.Find("Badge").GetComponent<Image>();
                number.text = Context.Loc.UiFormat("ui.cases.case", order);
                badge.enabled = false;
                if (entry == null)
                {
                    title.text = Context.Loc.Ui("ui.cases.locked");
                    status.text = "";
                    door.interactable = false;
                    continue;
                }
                var data = Context.Cases.Find(entry.Id);
                title.text = Context.Loc.Get(entry.Id, StringKeys.CaseTitle(entry.Id), data?.Title ?? entry.Id);
                Context.Save.Current.Cases.TryGetValue(entry.Id, out var progress);
                status.text = StatusKey(progress) is { } key ? Context.Loc.Ui(key) : "";
                if (progress?.Rank != null && progress.VariantsSolved.Count > 0)
                {
                    badge.sprite = Context.Art.Get("ui_badge_" + BadgeName(progress.Rank));
                    badge.enabled = badge.sprite != null;
                }
                var id = entry.Id;
                door.onClick.AddListener(() => _ = Open(id));
            }
            AddPackDoors();
        }

        private void AddPackDoors()
        {
            var save = Context.Save.Current;
            var sale = Context.Services.Config.Get(Services.RemoteKeys.SeasonalSale, Services.RemoteKeys.SeasonalSaleDefault);
            foreach (var entry in Context.Cases.Index.Where(e => e.InPack).OrderBy(e => e.Chapter).ThenBy(e => e.Order))
            {
                var listing = StoreCatalog.ForPack(entry.Pack);
                if (listing != null && !StoreCatalog.Listed(listing, sale, Entitlements.OwnsPack(save, entry.Pack), Context.ArtPending(entry.Pack))) continue;
                var door = UiList.Add(doorTemplate, doors, entry.Id);
                var product = StoreCatalog.ForPack(entry.Pack);
                Text(door, "Number").text = Context.Loc.Ui(product != null ? "ui.shop." + product.Id : "ui.cases.pack");
                door.transform.Find("Badge").GetComponent<Image>().enabled = false;
                var title = Text(door, "Title");
                var status = Text(door, "Status");
                var id = entry.Id;
                var pack = entry.Pack;
                if (!Entitlements.OwnsPack(save, pack))
                {
                    title.text = Context.Loc.Ui("ui.cases.packLocked");
                    status.text = Context.Loc.Ui("ui.cases.packShop");
                    door.onClick.AddListener(() => Router.Push(Context.Screens.shop));
                    continue;
                }
                var data = Context.Cases.Find(id);
                title.text = data != null ? Context.Loc.Get(id, StringKeys.CaseTitle(id), data.Title) : Context.Loc.Ui("ui.cases.packDownload");
                save.Cases.TryGetValue(id, out var progress);
                status.text = data == null ? "" : StatusKey(progress) is { } key ? Context.Loc.Ui(key) : "";
                door.onClick.AddListener(() => _ = OpenPackCase(id, pack, status));
            }
        }

        private async Awaitable OpenPackCase(string caseId, string pack, TMP_Text status)
        {
            if (!Context.Shop.Packs.IsInstalled(pack))
            {
                void Show(string p, float f)
                {
                    if (p == pack && status != null) status.text = Context.Loc.UiFormat("ui.shop.downloading", Mathf.RoundToInt(f * 100));
                }
                Context.Shop.Packs.Progress += Show;
                bool ok;
                try
                {
                    ok = await Context.Shop.Packs.Install(pack, destroyCancellationToken);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                finally
                {
                    Context.Shop.Packs.Progress -= Show;
                }
                if (!ok)
                {
                    if (status != null) status.text = Context.Loc.Ui("ui.cases.packOffline");
                    return;
                }
            }
            await Open(caseId);
        }

        private async Awaitable Open(string caseId)
        {
            try
            {
                var c = await Context.OpenCase(caseId, destroyCancellationToken);
                var fresh = c.State.Questions == 0 && c.State.Cards.Count <= c.Data.Reports.Count && c.State.Status == CaseStatus.InProgress;
                Router.Push(fresh ? (ScreenBase)Context.Screens.briefing : Context.Screens.caseScreen);
            }
            catch (OperationCanceledException)
            {
                // Screen closed while loading.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private static string StatusKey(CaseProgress progress)
        {
            if (progress == null) return null;
            if (progress.Status == CaseProgressMapper.StatusName(CaseStatus.Solved)) return "ui.cases.solved";
            if (progress.Status == CaseProgressMapper.StatusName(CaseStatus.Unsolved)) return "ui.cases.unsolved";
            return progress.Cards.Count > 0 ? "ui.cases.inProgress" : null;
        }

        /// <summary>Badge art ids use "chief" and "master" (ui_badge_chief / ui_badge_master).</summary>
        public static string BadgeName(string rank) => rank == Ranks.Master ? "master" : rank;

        private static TMP_Text Text(Component root, string child) => root.transform.Find(child).GetComponent<TMP_Text>();
    }
}
