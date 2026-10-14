using System;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Chapter map: one door per case (others locked), solved stamp and rank badge.</summary>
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
