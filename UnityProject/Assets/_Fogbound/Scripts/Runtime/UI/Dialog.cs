using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>What a <see cref="Dialog"/> says. Texts are already localised. Leaving any way but <c>Yes</c> is a no.</summary>
    public sealed class DialogText
    {
        public string Body;
        public string Yes;
        /// <summary>Null: a notice with one button.</summary>
        public string No;
        /// <summary>Both answers look the same (a question about the player's data must not nudge).</summary>
        public bool Neutral;
        /// <summary>More room for the text.</summary>
        public bool Tall;
        /// <summary>Optional line that opens something without answering (a policy page).</summary>
        public string Link;
        public Action OnLink;
    }

    /// <summary>
    /// A small question over the current screen. DECISION: it is made at runtime from the confirmation card of the
    /// Settings prefab, so it needs no prefab of its own and always looks like the rest of the game.
    /// </summary>
    public sealed class Dialog : MonoBehaviour
    {
        private Action<bool> _answer;

        public TMP_Text Body { get; private set; }
        public Button Yes { get; private set; }
        public Button No { get; private set; }

        public static Dialog Open(GameContext ctx, ScreenBase over, DialogText text, Action<bool> answer)
        {
            // Built under an inactive parent: the template's own labels must not start filling themselves.
            var holder = new GameObject("DialogHolder", typeof(RectTransform));
            holder.SetActive(false);
            var go = Instantiate(ctx.Screens.settings.DialogTemplate, holder.transform, false);
            go.name = "Dialog";
            foreach (var l in go.GetComponentsInChildren<LocalizedText>(true)) l.key = "";
            go.SetActive(true);
            var dialog = go.AddComponent<Dialog>();
            dialog.Fill(text, answer);
            go.transform.SetParent(over.transform, false);
            Destroy(holder);
            ThemeApplier.Apply(go, ctx.Theme, ctx.Settings);
            var landscape = OrientationWatcher.Landscape(((RectTransform)over.transform).rect.size);
            foreach (var r in go.GetComponentsInChildren<AdaptiveRect>(true)) r.Apply(landscape);
            go.transform.SetAsLastSibling();
            return dialog;
        }

        private void Fill(DialogText t, Action<bool> answer)
        {
            _answer = answer;
            var card = (RectTransform)transform.Find("Card");
            Body = card.Find("Ask").GetComponent<TMP_Text>();
            Yes = card.Find("Buttons/Confirm").GetComponent<Button>();
            No = card.Find("Buttons/Cancel").GetComponent<Button>();
            Body.text = t.Body;
            Wire(Yes, t.Yes, true, t.Neutral ? PaletteToken.Mist : PaletteToken.Gaslight);
            Wire(No, t.No, false, PaletteToken.Mist);
            if (t.Tall)
            {
                var rect = card.GetComponent<AdaptiveRect>();
                rect.portraitMin = new Vector2(0.05f, 0.14f);
                rect.portraitMax = new Vector2(0.95f, 0.86f);
                rect.landscapeMin = new Vector2(0.16f, 0.06f);
                rect.landscapeMax = new Vector2(0.84f, 0.94f);
            }
            if (t.Link == null) return;
            var link = Instantiate(No, card, false);
            link.name = "Link";
            Wire(link, t.Link, null, PaletteToken.Mist);
            link.onClick.AddListener(() => t.OnLink?.Invoke());
            Anchor((RectTransform)link.transform, new Vector2(0.06f, 0.32f), new Vector2(0.94f, 0.44f));
            Anchor(Body.rectTransform, new Vector2(0.06f, 0.47f), new Vector2(0.94f, 0.94f));
        }

        private void Wire(Button b, string caption, bool? answer, PaletteToken colour)
        {
            b.gameObject.SetActive(caption != null);
            b.onClick.RemoveAllListeners();
            b.interactable = true;
            if (caption != null) b.GetComponentInChildren<TMP_Text>(true).text = caption;
            if (b.TryGetComponent<ThemedImage>(out var plate)) plate.color = colour;
            if (answer is { } value) b.onClick.AddListener(() => Answer(value));
        }

        private static void Anchor(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Closes the dialog and reports the answer once.</summary>
        public void Answer(bool yes)
        {
            var answer = _answer;
            if (answer == null) return;
            _answer = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
            answer(yes);
        }
    }
}
