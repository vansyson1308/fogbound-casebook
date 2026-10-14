using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Every card by type, searchable (text, suspect, numbers), with stars; new cards pulse once; tap opens the detail. A search also lists
    /// matching lines from every suspect's transcript (Design Bible §2.4); tapping one opens that suspect at the line.
    /// DECISION: no separate "Pin this line" — facts a reply reveals are already filed as testimony cards by the engine.
    /// </summary>
    public sealed class CasebookTab : MonoBehaviour
    {
        private static readonly string[] TypeOrder = { CardTypes.Evidence, CardTypes.Testimony, CardTypes.Report, CardTypes.Deduction };

        [SerializeField] private TMP_InputField search;
        [SerializeField] private RectTransform content;
        [SerializeField] private TMP_Text sectionTemplate;
        [SerializeField] private CardView cardTemplate;
        [SerializeField] private TMP_Text empty;
        [SerializeField] private UnityEngine.UI.Button lineTemplate;

        public const int MaxLines = 30;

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
            UiList.Clear(content, sectionTemplate.gameObject, cardTemplate.gameObject, lineTemplate.gameObject);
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
                    view.Bind(info, _ctx, c.Data.Id, c.State.Starred.Contains(info.Id), newOnes.Contains(info.Id), _screen.ShowCardDetail, id => c.ToggleStar(id));
                    shown++;
                }
            }
            if (query.Length > 0) shown += AddLines(c, query);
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

        private int AddLines(CaseController c, string query)
        {
            var q = TextNormalizer.Normalize(query);
            var hits = new List<(string suspect, int turn, string text)>();
            foreach (var s in c.Data.Suspects)
            {
                var turn = 0;
                foreach (var e in c.State.TranscriptOf(s.Id))
                {
                    var index = turn++;
                    var qText = TranscriptText.Question(_ctx, c, e);
                    var aText = TranscriptText.Answer(_ctx, c, e);
                    if (aText != null && TextNormalizer.Normalize(aText).Contains(q)) hits.Add((s.Id, index, aText));
                    else if (qText != null && TextNormalizer.Normalize(qText).Contains(q)) hits.Add((s.Id, index, qText));
                }
            }
            if (hits.Count == 0) return 0;
            var header = UiList.Add(sectionTemplate, content, "section_lines");
            header.text = _ctx.Loc.Ui("ui.casebook.lines");
            foreach (var (suspect, turn, text) in hits.Take(MaxLines))
            {
                var row = UiList.Add(lineTemplate, content, $"line_{suspect}_{turn}");
                var name = _ctx.Loc.Get(c.Data.Id, StringKeys.SuspectName(suspect), c.Data.Suspect(suspect)?.Name);
                row.GetComponentInChildren<TMP_Text>().text = _ctx.Loc.UiFormat("ui.casebook.line", name, text);
                row.onClick.AddListener(() => _screen.OpenSuspect(suspect, turn));
            }
            return hits.Count;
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
