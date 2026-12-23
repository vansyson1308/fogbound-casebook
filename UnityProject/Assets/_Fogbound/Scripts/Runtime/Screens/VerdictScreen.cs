using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Verdict: Gully's arrest (or not), the culprit's scripted confession, "How it happened" with card thumbnails,
    /// Hattie's write-up, score breakdown and rank, Share, and Reopen with the next variant.
    /// </summary>
    public sealed class VerdictScreen : ScreenBase
    {
        [SerializeField] private TMP_Text headline;
        [SerializeField] private Image culprit;
        [SerializeField] private TMP_Text gullLine;
        [SerializeField] private TMP_Text confession;
        [SerializeField] private RectTransform story;
        [SerializeField] private RectTransform storyStepTemplate;
        [SerializeField] private TMP_Text writeup;
        [SerializeField] private TMP_Text score;
        [SerializeField] private RectTransform breakdown;
        [SerializeField] private RectTransform breakdownRowTemplate;
        [SerializeField] private Image rankBadge;
        [SerializeField] private TMP_Text rankName;
        [SerializeField] private Button share;
        [SerializeField] private Button shareImage;
        [SerializeField] private Button reopen;
        [SerializeField] private Button done;
        [SerializeField] private TMP_Text unlocked;

        private CaseController _case;

        protected override void OnBound()
        {
            _case = Context.ActiveCase;
            var data = _case.Data;
            var state = _case.State;
            var v = _case.Session.Variant;
            var solved = state.Status == CaseStatus.Solved;
            var culpritData = data.Suspect(v.Culprit);

            headline.text = Context.Loc.Ui(solved ? "ui.verdict.solved" : "ui.verdict.unsolved");
            gullLine.text = solved ? Context.Loc.Ui("ui.verdict.arrest") : Context.Loc.Ui("ui.accuse.wrong");
            culprit.sprite = Context.Art.Portrait(culpritData.Portrait, Moods.Broken);
            confession.text = "“" + Context.Loc.Get(data.Id, StringKeys.Confession(v.Id), v.Confession) + "”";

            UiList.Clear(story, storyStepTemplate.gameObject);
            var steps = data.Reveal.TryGetValue(v.Id, out var list) ? list : new List<RevealStep>();
            var lines = new List<string>();
            for (var i = 0; i < steps.Count; i++)
            {
                var text = Context.Loc.Get(data.Id, StringKeys.RevealStep(v.Id, i), steps[i].Text);
                lines.Add(text);
                var row = UiList.Add(storyStepTemplate, story, "step_" + i);
                row.Find("Text").GetComponent<TMP_Text>().text = $"{i + 1}. {text}";
                var thumbs = new[] { row.Find("Card0").GetComponent<Image>(), row.Find("Card1").GetComponent<Image>() };
                for (var t = 0; t < thumbs.Length; t++)
                {
                    var info = t < steps[i].Cards.Count ? _case.Session.Card(steps[i].Cards[t]) : null;
                    thumbs[t].sprite = info?.Icon != null ? Context.Art.Icon(info.Icon) : null;
                    thumbs[t].enabled = thumbs[t].sprite != null;
                }
            }

            var opener = data.HattieOpener != null ? Context.Loc.Get(data.Id, StringKeys.HattieOpener(data.Id), data.HattieOpener) + " " : "";
            writeup.text = opener + string.Join(" ", lines);

            score.text = Context.Loc.UiFormat("ui.verdict.score", state.Score);
            var rank = state.Rank ?? Scoring.Rank(state.Score);
            rankName.text = Context.Loc.Ui("ui.rank." + rank);
            rankBadge.sprite = Context.Art.Get("ui_badge_" + CaseSelectScreen.BadgeName(rank));
            rankBadge.enabled = rankBadge.sprite != null;
            BuildBreakdown(state, data, v);

            share.onClick.AddListener(Share);
            shareImage.onClick.AddListener(() => _ = ShareImage());
            reopen.onClick.AddListener(Reopen);
            // The daily has one attempt: no reopen; Done returns to the front page.
            reopen.gameObject.SetActive(!_case.IsDaily);
            done.onClick.AddListener(Leave);
            share.gameObject.SetActive(Context.Services.Share.Available);
            shareImage.gameObject.SetActive(Context.Services.Share.Images);
            AddNextCase();
            ShowUnlocked();
            _case.Settled += ShowUnlocked;
            _case.Funnel("verdict_seen");
            _ = _case.Flush();
        }

        /// <summary>The natural next step is another case of the same arc; it stands before "Back to the cases".</summary>
        private void AddNextCase()
        {
            var entry = _case.IsDaily ? null : Context.Cases.Index.FirstOrDefault(e => e.Id == _case.Data.Id);
            if (entry == null) return;
            // Within the free arc or within the owned pack; this case is closed although its save may still be on the way.
            var chain = Context.Cases.Index.Where(e => e.Pack == entry.Pack && e.Id != entry.Id && Context.Cases.IsLoaded(e.Id)).Select(e => e.Id);
            var next = Journey.Next(chain, Context.Save.Current);
            if (next == null) return;
            var b = Instantiate(done, done.transform.parent, false);
            b.name = "NextCase";
            b.GetComponentInChildren<LocalizedText>(true).key = "";
            b.GetComponentInChildren<TMP_Text>(true).text = Context.Loc.Ui("ui.verdict.next");
            b.transform.SetSiblingIndex(done.transform.GetSiblingIndex());
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => _ = OpenStory(next, replace: true));
        }

        private void OnDestroy()
        {
            if (_case != null) _case.Settled -= ShowUnlocked;
        }

        private void ShowUnlocked()
        {
            if (this == null) return;
            var earned = _case.LastAchievements;
            unlocked.gameObject.SetActive(earned.Count > 0);
            if (earned.Count > 0)
                unlocked.text = Context.Loc.UiFormat("ui.verdict.unlocked", string.Join(", ", earned.Select(id => Context.Loc.Ui("ui.ach." + id))));
        }

        private void Leave()
        {
            if (_case.IsDaily) Router.PopTo<MorningEditionScreen>();
            else Router.PopTo<CaseSelectScreen>();
        }

        private void BuildBreakdown(CaseState state, CaseData data, VariantData v)
        {
            UiList.Clear(breakdown, breakdownRowTemplate.gameObject);
            // Exact breakdown from this session's accusation; after a restart only the penalties can be rebuilt.
            var solved = state.Status == CaseStatus.Solved;
            var b = _case.LastScore ?? Scoring.Score(solved, solved, solved, solved ? 2 : 0, state.Questions, data.Par,
                state.Hints, state.Rescues.Count, state.Attempts - 1, !solved);
            var rows = new (string key, int value)[]
            {
                ("ui.verdict.b.culprit", b.Culprit), ("ui.verdict.b.motive", b.Motive), ("ui.verdict.b.method", b.Method),
                ("ui.verdict.b.proof", b.Proof), ("ui.verdict.b.overPar", -b.OverParPenalty), ("ui.verdict.b.hints", -b.HintPenalty),
                ("ui.verdict.b.rescue", -b.RescuePenalty), ("ui.verdict.b.attempts", -b.AttemptPenalty),
            };
            foreach (var (key, value) in rows.Where(r => r.value != 0))
            {
                var row = UiList.Add(breakdownRowTemplate, breakdown, key);
                row.Find("Label").GetComponent<TMP_Text>().text = Context.Loc.Ui(key);
                row.Find("Value").GetComponent<TMP_Text>().text = value > 0 ? "+" + value : value.ToString();
            }
        }

        private void Share()
        {
            if (_case.IsDaily && _case.DailyResult is { } dr)
            {
                var streakNow = DailyStats.Summarise(Context.Save.Current.Daily, _case.Daily.Date).Streak;
                _ = Context.Services.Share.Text(ShareText.Daily(dr.Number, System.TimeSpan.FromSeconds(dr.Seconds), streakNow,
                    dr.Clues, dr.CluesTotal, dr.Deductions, dr.DeductionsTotal, dr.Solved, dr.Hints));
                Context.Services.Analytics.Event("share", new Dictionary<string, object> { ["type"] = "daily_grid" });
                return;
            }
            var data = _case.Data;
            var state = _case.State;
            var title = Context.Loc.Get(data.Id, StringKeys.CaseTitle(data.Id), data.Title);
            var rank = Context.Loc.Ui("ui.rank." + (state.Rank ?? Scoring.Rank(state.Score)));
            _ = Context.Services.Share.Text(ShareText.Story(title, rank, state.Score, state.Status == CaseStatus.Solved, state.Questions, data.Par, state.Hints));
            Context.Services.Analytics.Event("share", new Dictionary<string, object> { ["type"] = "story" });
        }

        private async Awaitable ShareImage()
        {
            var data = _case.Data;
            var state = _case.State;
            var solved = state.Status == CaseStatus.Solved;
            var loc = Context.Loc;
            var title = _case.IsDaily
                ? loc.UiFormat("ui.share.dailyTitle", _case.Daily.Number)
                : loc.Get(data.Id, StringKeys.CaseTitle(data.Id), data.Title);
            var numbers = loc.UiFormat("ui.share.storyNumbers", state.Score, state.Questions, data.Par);
            var png = await ShareCard.Render(Context.Screens.shareCard, Context, title,
                loc.Ui(solved ? "ui.share.closed" : "ui.share.unsolved"), numbers, state.Rank ?? Scoring.Rank(state.Score));
            if (png == null) return;
            _ = Context.Services.Share.Image(png, title);
            Context.Services.Analytics.Event("share", new Dictionary<string, object> { ["type"] = _case.IsDaily ? "daily_image" : "story_image" });
        }

        private void Reopen()
        {
            _case.ReopenWithNextVariant();
            Router.PopTo<CaseSelectScreen>();
            Router.Push(Context.Screens.briefing);
        }

        public override bool OnBack()
        {
            Leave();
            return true;
        }
    }
}
