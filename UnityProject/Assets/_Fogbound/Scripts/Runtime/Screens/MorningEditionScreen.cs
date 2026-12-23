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
    /// The Morning Edition (GDD §11.2, Design Bible §2.6): today's front page, Play / Resume, and after the one attempt
    /// the result, the spoiler-free share grid, Wordle-style stats, the day's leaderboard and the reminder opt-in.
    /// Fully offline except the leaderboard list.
    /// </summary>
    public sealed class MorningEditionScreen : ScreenBase
    {
        public const int LeaderboardRows = 10;

        [SerializeField] private Button back;
        [SerializeField] private TMP_Text edition;
        [SerializeField] private TMP_Text headline;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private TMP_Text streak;
        [SerializeField] private Button play;
        [SerializeField] private TMP_Text playLabel;
        [SerializeField] private GameObject results;
        [SerializeField] private TMP_Text resultLine;
        [Tooltip("On-screen grid: our fonts carry no emoji, so rows are drawn with UI icons; the shared text keeps emoji.")]
        [SerializeField] private TMP_Text gridHeader;
        [SerializeField] private RectTransform gridRows;
        [SerializeField] private RectTransform gridRowTemplate;
        [SerializeField] private Image gridIconTemplate;
        [SerializeField] private Button share;
        [SerializeField] private Button shareImage;
        [SerializeField] private TMP_Text[] statValues = new TMP_Text[4];
        [SerializeField] private RectTransform distribution;
        [SerializeField] private RectTransform distributionRowTemplate;
        [SerializeField] private RectTransform leaderboard;
        [SerializeField] private RectTransform leaderboardRowTemplate;
        [SerializeField] private TMP_Text leaderboardNote;
        [SerializeField] private TMP_Text nextEdition;
        [SerializeField] private GameObject noContent;
        [SerializeField] private GameObject notifyPanel;
        [SerializeField] private Button notifyYes;
        [SerializeField] private Button notifyNo;
        [SerializeField] private Toast toast;

        private DailyPick _pick;
        private CaseData _mini;

        public DailyPick Pick => _pick;
        public bool NotifyShowing => notifyPanel.activeSelf;

        protected override void OnBound()
        {
            back.onClick.AddListener(Router.Pop);
            play.onClick.AddListener(() => _ = PlayToday());
            share.onClick.AddListener(ShareGrid);
            share.gameObject.SetActive(Context.Services.Share.Available);
            shareImage.gameObject.SetActive(Context.Services.Share.Images);
            shareImage.onClick.AddListener(() => _ = ShareImage());
            notifyYes.onClick.AddListener(() => _ = AnswerNotify(true));
            notifyNo.onClick.AddListener(() => _ = AnswerNotify(false));
            notifyPanel.SetActive(false);
            _ = Load();
        }

        public override void Show()
        {
            base.Show();
            if (_mini != null) Refresh();
        }

        private async Awaitable Load()
        {
            var hasContent = Context.Cases.Minis.Count > 0;
            noContent.SetActive(!hasContent);
            play.gameObject.SetActive(false);
            results.SetActive(false);
            if (!hasContent) return;
            try
            {
                _pick = Context.TodayPick();
                _mini = await Context.Cases.Load(_pick.MiniId, destroyCancellationToken);
                await Context.Loc.Preload(_pick.MiniId);
                Refresh();
            }
            catch (OperationCanceledException)
            {
                // Screen closed while loading.
            }
        }

        private void Refresh()
        {
            var loc = Context.Loc;
            var culture = CultureInfo.GetCultureInfo(loc.Lang == "vi" ? "vi-VN" : "en-GB");
            var date = DailyScheduler.ParseDateKey(_pick.Date).ToString("D", culture);
            edition.text = loc.UiFormat("ui.me.edition", _pick.Number, date);
            headline.text = loc.Get(_mini.Id, StringKeys.CaseHeadline(_mini.Id), _mini.Public.Headline);
            summary.text = loc.Get(_mini.Id, StringKeys.CaseSummary(_mini.Id), _mini.Public.Summary);

            var save = Context.Save.Current;
            var stats = DailyStats.Summarise(save.Daily, _pick.Date);
            streak.text = loc.UiFormat("ui.me.streak", stats.Streak);
            var played = DailyStats.Played(save.Daily, _pick.Date);
            var inProgress = save.Cases.TryGetValue(CaseController.DailySaveKey(_pick.Date), out var p) && p.Cards.Count > 0;
            play.gameObject.SetActive(!played);
            playLabel.text = loc.Ui(inProgress ? "ui.me.resume" : "ui.me.play");
            results.SetActive(played);
            var wait = NextEditionIn(Context.UtcNow());
            nextEdition.text = loc.UiFormat("ui.me.next", $"{(int)wait.TotalHours}:{wait.Minutes:00}");
            if (!played) return;

            var r = save.Daily.History[_pick.Date];
            resultLine.text = loc.UiFormat(r.Solved ? "ui.me.solved" : "ui.me.missed", r.Score, r.Q, Clock(r.Seconds));
            BuildGrid(r, stats.Streak);
            statValues[0].text = stats.Played.ToString(CultureInfo.InvariantCulture);
            statValues[1].text = stats.WinPercent.ToString(CultureInfo.InvariantCulture);
            statValues[2].text = stats.Streak.ToString(CultureInfo.InvariantCulture);
            statValues[3].text = stats.MaxStreak.ToString(CultureInfo.InvariantCulture);
            BuildDistribution(stats, r.Solved ? DailyStats.Bucket(r.Q) : -1);
            _ = LoadLeaderboard();
            if (!save.Notify.Asked && r.Solved) ShowNotifyAsk();
        }

        /// <summary>Same rows as the share text (clues, deductions, verdict + hints), as icons: found = ink, missing = faded.</summary>
        private void BuildGrid(DailyResult r, int streakNow)
        {
            gridHeader.text = Context.Loc.UiFormat("ui.me.gridHeader", r.Number.ToString("000", CultureInfo.InvariantCulture), Clock(r.Seconds), streakNow);
            UiList.Clear(gridRows, gridRowTemplate.gameObject);
            Row("clues", "ui_icon_magnifier", r.Clues, r.CluesTotal);
            Row("deductions", "ui_icon_board", r.Deductions, r.DeductionsTotal);
            var verdict = UiList.Add(gridRowTemplate, gridRows, "verdict");
            Icon(verdict, r.Solved ? "ui_stamp_closed" : "ui_stamp_unsolved", true);
            for (var i = 0; i < r.Hints; i++) Icon(verdict, "ui_icon_hint", true);

            void Row(string name, string sprite, int done, int total)
            {
                var row = UiList.Add(gridRowTemplate, gridRows, name);
                for (var i = 0; i < total; i++) Icon(row, sprite, i < done);
            }
        }

        private void Icon(RectTransform row, string sprite, bool on)
        {
            var icon = UiList.Add(gridIconTemplate, row, sprite);
            icon.sprite = Context.Art.Get(sprite);
            // The verdict stamp is a wide sprite: give it room in the row.
            if (sprite.StartsWith("ui_stamp")) icon.GetComponent<LayoutElement>().preferredWidth = 220;
            icon.color = on ? Context.Theme.ink : new Color(Context.Theme.ink.r, Context.Theme.ink.g, Context.Theme.ink.b, 0.2f);
        }

        private string GridText(DailyResult r, int streakNow) =>
            ShareText.Daily(r.Number, TimeSpan.FromSeconds(r.Seconds), streakNow, r.Clues, r.CluesTotal, r.Deductions, r.DeductionsTotal, r.Solved, r.Hints);

        private static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        /// <summary>Time until 00:00 UTC, when the next edition appears for everyone.</summary>
        public static TimeSpan NextEditionIn(DateTime utcNow) => utcNow.Date.AddDays(1) - utcNow;

        private void BuildDistribution(DailySummary stats, int highlight)
        {
            UiList.Clear(distribution, distributionRowTemplate.gameObject);
            var max = Math.Max(1, stats.Distribution.Max());
            for (var i = 0; i < stats.Distribution.Count; i++)
            {
                var row = UiList.Add(distributionRowTemplate, distribution, "bucket_" + i);
                row.Find("Label").GetComponent<TMP_Text>().text = DailySummary.BucketLabels[i];
                var bar = row.Find("Bar").GetComponent<Image>();
                bar.fillAmount = Mathf.Max(0.08f, stats.Distribution[i] / (float)max);
                bar.color = i == highlight ? Context.Theme.gaslight : Context.Theme.fog;
                row.Find("Bar/Count").GetComponent<TMP_Text>().text = stats.Distribution[i].ToString(CultureInfo.InvariantCulture);
            }
        }

        private async Awaitable LoadLeaderboard()
        {
            UiList.Clear(leaderboard, leaderboardRowTemplate.gameObject);
            leaderboardNote.text = Context.Loc.Ui("ui.me.boardLoading");
            try
            {
                var top = await Context.Services.Leaderboard.Top(DailyScheduler.LeaderboardId(_pick.Date), LeaderboardRows);
                if (this == null) return;
                leaderboardNote.text = top.Count == 0 ? Context.Loc.Ui("ui.me.boardEmpty") : "";
                foreach (var e in top)
                {
                    var (score, q, sec) = DailyLeaderboard.Unpack(e.Score);
                    var row = UiList.Add(leaderboardRowTemplate, leaderboard, "rank_" + e.Rank);
                    row.Find("Rank").GetComponent<TMP_Text>().text = e.Rank.ToString(CultureInfo.InvariantCulture);
                    row.Find("Name").GetComponent<TMP_Text>().text = e.PlayerName + (e.Assisted ? " " + Context.Loc.Ui("ui.me.assisted") : "");
                    row.Find("Score").GetComponent<TMP_Text>().text = Context.Loc.UiFormat("ui.me.boardScore", score, q, Clock(sec));
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[daily] leaderboard unavailable: {e.Message}");
                if (this != null) leaderboardNote.text = Context.Loc.Ui("ui.me.boardOffline");
            }
        }

        public async Awaitable PlayToday()
        {
            try
            {
                await Context.OpenDaily(_pick, destroyCancellationToken);
                Router.Push(Context.Screens.caseScreen);
            }
            catch (OperationCanceledException)
            {
                // Screen closed while loading.
            }
        }

        private void ShareGrid()
        {
            var r = Context.Save.Current.Daily.History[_pick.Date];
            _ = Context.Services.Share.Text(GridText(r, DailyStats.Summarise(Context.Save.Current.Daily, _pick.Date).Streak));
            Context.Services.Analytics.Event("share", new Dictionary<string, object> { ["type"] = "daily_grid" });
        }

        private async Awaitable ShareImage()
        {
            var r = Context.Save.Current.Daily.History[_pick.Date];
            var stats = DailyStats.Summarise(Context.Save.Current.Daily, _pick.Date);
            var loc = Context.Loc;
            var png = await ShareCard.Render(Context.Screens.shareCard, Context,
                loc.UiFormat("ui.share.dailyTitle", r.Number),
                loc.Ui(r.Solved ? "ui.share.closed" : "ui.share.unsolved"),
                loc.UiFormat("ui.share.dailyNumbers", r.Q, Clock(r.Seconds), stats.Streak),
                Progression.TitleFor(Context.Save.Current.Xp).Id);
            if (png == null) return;
            _ = Context.Services.Share.Image(png, GridText(r, stats.Streak));
            Context.Services.Analytics.Event("share", new Dictionary<string, object> { ["type"] = "daily_image" });
        }

        private void ShowNotifyAsk()
        {
            notifyPanel.SetActive(true);
            notifyPanel.transform.SetAsLastSibling();
        }

        public async Awaitable AnswerNotify(bool yes)
        {
            notifyPanel.SetActive(false);
            await Context.Save.Update(d => d with { Notify = d.Notify with { Asked = true, Enabled = yes } });
            Context.Services.Analytics.Event("notify_optin", new Dictionary<string, object> { ["enabled"] = yes });
            await DailyNotifications.Replan(Context);
            if (yes && this != null) toast.Show(Context.Loc.UiFormat("ui.me.notifyOn", Context.Save.Current.Notify.Hour));
        }

        public override bool OnBack()
        {
            if (notifyPanel.activeSelf)
            {
                _ = AnswerNotify(false);
                return true;
            }
            return false;
        }
    }
}
