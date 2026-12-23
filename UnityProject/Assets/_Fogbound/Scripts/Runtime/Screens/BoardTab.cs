using System;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// The corkboard: tap card A then card B; red string shows the link. A true contradiction becomes a gold deduction
    /// card; otherwise Hattie demurs (three misses → she offers a hint). Hattie's hunch after 90 s of no progress.
    /// </summary>
    public sealed class BoardTab : MonoBehaviour
    {
        public const float HunchAfterSeconds = 90f;

        [SerializeField] private RectTransform pins;
        [SerializeField] private CardView template;
        [SerializeField] private RectTransform stringLine;
        [SerializeField] private TMP_Text help;

        private CaseScreen _screen;
        private GameContext _ctx;
        private string _first;
        private float _idle;
        private int _cardsAtLastProgress;
        private bool _hunchShown;

        public void Bind(CaseScreen screen, GameContext ctx)
        {
            _screen = screen;
            _ctx = ctx;
            stringLine.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (_screen == null) return;
            var c = _screen.Case;
            UiList.Clear(pins, template.gameObject);
            foreach (var id in c.State.Cards.OrderBy(id => c.State.Starred.Contains(id) ? 0 : 1))
            {
                var info = c.Session.Card(id);
                if (info == null) continue;
                var view = UiList.Add(template, pins, id);
                view.Bind(info, _ctx, c.Data.Id, c.State.Starred.Contains(id), false, Tap, null);
                view.SetSelected(id == _first);
            }
            help.text = _ctx.Loc.Ui(_first == null ? "ui.board.help" : "ui.board.help2");
        }

        /// <summary>Selects a card; the second tap links the pair.</summary>
        public void Tap(string cardId)
        {
            var c = _screen.Case;
            if (_first == null || _first == cardId)
            {
                _first = _first == cardId ? null : cardId;
                foreach (var v in pins.GetComponentsInChildren<CardView>()) v.SetSelected(v.CardId == _first);
                help.text = _ctx.Loc.Ui(_first == null ? "ui.board.help" : "ui.board.help2");
                return;
            }
            var a = _first;
            _first = null;
            DrawString(a, cardId);
            var r = c.Link(a, cardId);
            if (r.Made)
            {
                var info = c.Session.Card(r.DeductionId);
                _screen.ToastView.Show(_ctx.Loc.Ui("ui.board.made") + " " + CardView.CardText(_ctx, c.Data.Id, info), 4f);
                _idle = 0;
                _hunchShown = false;
            }
            else if (r.AlreadyMade)
                _screen.ToastView.Show(_ctx.Loc.Ui("ui.board.already"));
            else if (r.Ok)
            {
                var face = _ctx.Art.Get("char_hattie_worried");
                if (r.OfferHint)
                    _screen.Hattie.Show(face, _ctx.Loc.Ui("ui.board.offer"), _ctx.Loc.Ui("ui.case.hint"), () => _screen.ShowHint(1), _ctx.Loc.Ui("ui.common.close"), null);
                else
                    _screen.Hattie.Show(face, _ctx.Loc.Ui(r.Miss switch
                    {
                        LinkMiss.PartnerInCasebook => "ui.board.fail.partner",
                        LinkMiss.PartnerNotFound => "ui.board.fail.missing",
                        _ => "ui.board.fail",
                    }), _ctx.Loc.Ui("ui.common.close"), null);
            }
            Refresh();
        }

        private void DrawString(string a, string b)
        {
            var va = pins.Find(a) as RectTransform;
            var vb = pins.Find(b) as RectTransform;
            if (va == null || vb == null) return;
            var parent = (RectTransform)stringLine.parent;
            var pa = (Vector2)parent.InverseTransformPoint(va.position);
            var pb = (Vector2)parent.InverseTransformPoint(vb.position);
            stringLine.anchorMin = stringLine.anchorMax = new Vector2(0.5f, 0.5f);
            stringLine.pivot = new Vector2(0, 0.5f);
            stringLine.anchoredPosition = pa - (Vector2)parent.rect.center;
            stringLine.sizeDelta = new Vector2(Vector2.Distance(pa, pb), 8f);
            stringLine.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(pb.y - pa.y, pb.x - pa.x) * Mathf.Rad2Deg);
            stringLine.gameObject.SetActive(true);
            stringLine.SetAsLastSibling();
            _ = HideString();
        }

        private async Awaitable HideString()
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(0.8f, destroyCancellationToken);
                stringLine.gameObject.SetActive(false);
            }
            catch (OperationCanceledException)
            {
                // Tab destroyed.
            }
        }

        private void Update()
        {
            if (_screen == null || _screen.Case == null) return;
            var count = _screen.Case.State.Cards.Count;
            if (count != _cardsAtLastProgress)
            {
                _cardsAtLastProgress = count;
                _idle = 0;
                _hunchShown = false;
            }
            _idle += Time.unscaledDeltaTime;
            if (_hunchShown || _idle < HunchAfterSeconds || !_ctx.Settings.Hunches || !_screen.Case.Session.HasHunch || _screen.Hattie.IsOpen) return;
            _hunchShown = true;
            _screen.Hattie.Show(_ctx.Art.Get("char_hattie_thinking"), _ctx.Loc.Ui("ui.board.hunch"), _ctx.Loc.Ui("ui.common.close"), null);
        }
    }
}
