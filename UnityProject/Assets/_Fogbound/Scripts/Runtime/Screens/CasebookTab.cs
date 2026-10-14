using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>Every card by type, searchable (text, suspect, numbers), with stars; new cards pulse once.</summary>
    public sealed class CasebookTab : MonoBehaviour
    {
        private static readonly string[] TypeOrder = { CardTypes.Evidence, CardTypes.Testimony, CardTypes.Report, CardTypes.Deduction };

        [SerializeField] private TMP_InputField search;
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text sectionTemplate;
        [SerializeField] private CardView cardTemplate;
        [SerializeField] private TMP_Text empty;

        private CaseScreen _screen;
        private GameContext _ctx;
        private readonly HashSet<string> _seen = new HashSet<string>();

        public void Bind(CaseScreen screen, GameContext ctx)
        {
            _screen = screen;
            _ctx = ctx;
            search.onValueChanged.AddListener(_ => Refresh());
        }

        public void Refresh()
        {
            if (_screen == null) return;
            var c = _screen.Case;
            UiList.Clear(content, sectionTemplate.gameObject, cardTemplate.gameObject);
            var query = (search.text ?? "").Trim();
            var shown = 0;
            var newOnes = c.State.NewCards.ToArray();
            foreach (var type in TypeOrder)
            {
                var cards = c.State.Cards
                    .Select(id => c.Session.Card(id))
                    .Where(info => info != null && info.Type == type && Matches(c, info, query))
                    .OrderBy(info => c.State.Starred.Contains(info.Id) ? 0 : 1)
                    .ToList();
                if (cards.Count == 0) continue;
                var header = UiList.Add(sectionTemplate, content, "section_" + type);
                header.text = _ctx.Loc.Ui("ui.casebook.type." + type);
                foreach (var info in cards)
                {
                    var view = UiList.Add(cardTemplate, content, info.Id);
                    view.Bind(info, _ctx, c.Data.Id, c.State.Starred.Contains(info.Id), newOnes.Contains(info.Id), null, id => c.ToggleStar(id));
                    shown++;
                }
            }
            empty.gameObject.SetActive(shown == 0);
            foreach (var id in newOnes) _seen.Add(id);
        }

        // New cards pulse while the Casebook is open; they count as seen once the player leaves it.
        private void OnDisable()
        {
            if (_screen?.Case == null || _seen.Count == 0) return;
            var seen = _seen.ToArray();
            _seen.Clear();
            _screen.Case.MarkSeen(seen);
        }

        private bool Matches(CaseController c, CardInfo info, string query)
        {
            if (query.Length == 0) return true;
            var q = TextNormalizer.Normalize(query);
            var text = TextNormalizer.Normalize(CardView.CardText(_ctx, c.Data.Id, info));
            if (text.Contains(q)) return true;
            if (info.Suspect == null) return false;
            var name = TextNormalizer.Normalize(_ctx.Loc.Get(c.Data.Id, StringKeys.SuspectName(info.Suspect), c.Data.Suspect(info.Suspect)?.Name));
            return name.Contains(q);
        }
    }
}
