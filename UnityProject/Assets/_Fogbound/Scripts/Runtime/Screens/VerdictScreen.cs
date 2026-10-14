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
        [SerializeField] private Button reopen;
        [SerializeField] private Button done;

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
            reopen.onClick.AddListener(Reopen);
            done.onClick.AddListener(() => Router.PopTo<CaseSelectScreen>());
            _case.Funnel("verdict_seen");
            _ = _case.Flush();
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
            var data = _case.Data;
            var state = _case.State;
            var title = Context.Loc.Get(data.Id, StringKeys.CaseTitle(data.Id), data.Title);
            var rank = Context.Loc.Ui("ui.rank." + (state.Rank ?? Scoring.Rank(state.Score)));
            _ = Context.Services.Share.Text(ShareText.Story(title, rank, state.Score, state.Status == CaseStatus.Solved, state.Questions, data.Par, state.Hints));
            Context.Services.Analytics.Event("share", new Dictionary<string, object> { ["type"] = "story" });
        }

        private void Reopen()
        {
            _case.ReopenWithNextVariant();
            Router.PopTo<CaseSelectScreen>();
            Router.Push(Context.Screens.briefing);
        }

        public override bool OnBack()
        {
            Router.PopTo<CaseSelectScreen>();
            return true;
        }
    }
}
