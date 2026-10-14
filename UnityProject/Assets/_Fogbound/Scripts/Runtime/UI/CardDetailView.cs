using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Casebook card detail (tap a card): the full card, where it came from, the deductions it is part of, a star toggle
    /// and "Show to…" (opens that suspect and presents the card). Content comes from Core <see cref="CardDetails"/>.
    /// </summary>
    public sealed class CardDetailView : MonoBehaviour
    {
        public GameObject panel;
        public CardView card;
        public TMP_Text source;
        public TMP_Text linked;
        public Button star;
        public TMP_Text starLabel;
        public Button close;
        public GameObject showToGroup;
        public RectTransform showTo;
        public Button suspectTemplate;

        private CaseScreen _screen;
        private GameContext _ctx;

        public string CardId { get; private set; }
        public bool IsOpen => panel.activeSelf;

        public void Bind(CaseScreen screen, GameContext ctx)
        {
            _screen = screen;
            _ctx = ctx;
            close.onClick.AddListener(Hide);
            star.onClick.AddListener(() =>
            {
                if (CardId == null) return;
                _screen.Case.ToggleStar(CardId);
                Open(CardId);
            });
            panel.SetActive(false);
        }

        public void Open(string cardId)
        {
            var c = _screen.Case;
            var detail = CardDetails.For(c.Data, c.State, cardId);
            if (detail == null)
            {
                Hide();
                return;
            }
            CardId = cardId;
            var starred = c.State.Starred.Contains(cardId);
            card.Bind(detail.Card, _ctx, c.Data.Id, starred, false, null, null);
            source.text = SourceLine(c, detail);
            linked.text = LinkedLines(c, detail);
            starLabel.text = _ctx.Loc.Ui(starred ? "ui.card.unstar" : "ui.card.star");
            BuildShowTo(c, detail);
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            CardId = null;
            panel.SetActive(false);
        }

        private string SourceLine(CaseController c, CardDetail d)
        {
            var data = c.Data;
            switch (d.Source)
            {
                case CardSource.Scene:
                    var scene = data.Scenes.FirstOrDefault(s => s.Id == d.SceneId);
                    return scene == null
                        ? _ctx.Loc.Ui("ui.card.source.evidence")
                        : _ctx.Loc.UiFormat("ui.card.source.scene", _ctx.Loc.Get(data.Id, StringKeys.SceneTitle(scene.Id), scene.Title));
                case CardSource.Suspect:
                    return _ctx.Loc.UiFormat("ui.card.source.suspect", Name(data, d.Suspect));
                case CardSource.Report:
                    return _ctx.Loc.Ui("ui.card.source.report");
                default:
                    var pair = d.Pair.Select(id => c.Session.Card(id)).Where(i => i != null).Select(i => "• " + CardView.CardText(_ctx, data.Id, i));
                    return _ctx.Loc.Ui("ui.card.source.deduction") + "\n" + string.Join("\n", pair);
            }
        }

        private string LinkedLines(CaseController c, CardDetail d)
        {
            if (d.Source == CardSource.Deduction) return "";
            if (d.MadeDeductions.Count == 0) return _ctx.Loc.Ui("ui.card.linked.none");
            var lines = d.MadeDeductions.Select(id => c.Session.Card(id)).Where(i => i != null).Select(i => "• " + CardView.CardText(_ctx, c.Data.Id, i));
            return _ctx.Loc.Ui("ui.card.linked") + "\n" + string.Join("\n", lines);
        }

        private void BuildShowTo(CaseController c, CardDetail d)
        {
            UiList.Clear(showTo, suspectTemplate.gameObject);
            showToGroup.SetActive(d.Presentable);
            if (!d.Presentable) return;
            foreach (var s in c.Data.Suspects.Where(s => !c.State.IsLocked(s.Id)))
            {
                var b = UiList.Add(suspectTemplate, showTo, "show_" + s.Id);
                b.GetComponentInChildren<TMP_Text>().text = Name(c.Data, s.Id);
                var suspectId = s.Id;
                var cardId = d.Card.Id;
                b.onClick.AddListener(() =>
                {
                    Hide();
                    _screen.OpenSuspect(suspectId).Present(cardId);
                });
            }
        }

        private string Name(CaseData data, string suspect) =>
            suspect == null ? "" : _ctx.Loc.Get(data.Id, StringKeys.SuspectName(suspect), data.Suspect(suspect)?.Name ?? suspect);
    }
}
