using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Modal list of Casebook cards to present to a suspect (starred first). Picking closes it.</summary>
    public sealed class CardPicker : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text title;
        public RectTransform content;
        public CardView template;
        public Button cancel;

        private Action<string> _onPick;

        public bool IsOpen => panel.activeSelf;

        public void Show(GameContext ctx, CaseController c, string heading, Action<string> onPick)
        {
            _onPick = onPick;
            title.text = heading;
            UiList.Clear(content, template.gameObject);
            var cards = c.State.Cards.OrderBy(id => c.State.Starred.Contains(id) ? 0 : 1).ToList();
            foreach (var id in cards)
            {
                var info = c.Session.Card(id);
                if (info == null) continue;
                var view = UiList.Add(template, content, id);
                view.Bind(info, ctx, c.Data.Id, c.State.Starred.Contains(id), false, Pick, null);
            }
            cancel.onClick.RemoveAllListeners();
            cancel.onClick.AddListener(Hide);
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }

        public void Hide() => panel.SetActive(false);

        private void Pick(string cardId)
        {
            Hide();
            _onPick?.Invoke(cardId);
        }
    }
}
