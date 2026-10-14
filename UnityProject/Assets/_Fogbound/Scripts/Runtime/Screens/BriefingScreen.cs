using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Newspaper front page (headline, engraving, summary), then Gully's lines one tap at a time, then "Take the case".</summary>
    public sealed class BriefingScreen : ScreenBase
    {
        [SerializeField] private TMP_Text headline;
        [SerializeField] private TMP_Text summary;
        [SerializeField] private Image engraving;
        [SerializeField] private GameObject gullPanel;
        [SerializeField] private Image gullPortrait;
        [SerializeField] private TMP_Text gullLine;
        [SerializeField] private GameObject tapHint;
        [SerializeField] private Button advance;
        [SerializeField] private Button take;
        [SerializeField] private Button back;

        private int _line = -1;

        protected override void OnBound()
        {
            var c = Context.ActiveCase;
            var data = c.Data;
            headline.text = Context.Loc.Get(data.Id, StringKeys.CaseHeadline(data.Id), data.Public.Headline);
            summary.text = Context.Loc.Get(data.Id, StringKeys.CaseSummary(data.Id), data.Public.Summary);
            engraving.sprite = Context.Art.Get(data.Public.VictimPortrait);
            engraving.enabled = engraving.sprite != null;
            gullPortrait.sprite = Context.Art.Get("char_gully_neutral");
            gullPanel.SetActive(false);
            take.gameObject.SetActive(false);
            advance.onClick.AddListener(Advance);
            take.onClick.AddListener(() => Router.Replace(Context.Screens.caseScreen));
            back.onClick.AddListener(Router.Pop);
            c.Funnel("briefing_seen");
        }

        /// <summary>Next Gully line; after the last one only "Take the case" remains.</summary>
        public void Advance()
        {
            var data = Context.ActiveCase.Data;
            _line++;
            if (_line >= data.Public.Briefing.Count)
            {
                advance.gameObject.SetActive(false);
                tapHint.SetActive(false);
                take.gameObject.SetActive(true);
                return;
            }
            gullPanel.SetActive(true);
            gullLine.text = Context.Loc.Get(data.Id, StringKeys.CaseBriefing(data.Id, _line), data.Public.Briefing[_line]);
            if (_line == data.Public.Briefing.Count - 1)
            {
                advance.gameObject.SetActive(false);
                tapHint.SetActive(false);
                take.gameObject.SetActive(true);
            }
        }
    }
}
