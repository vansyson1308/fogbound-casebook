using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Hattie's (or Gully's) bubble: portrait, a line, up to two buttons.</summary>
    public sealed class SpeechBubble : MonoBehaviour
    {
        public GameObject panel;
        public Image portrait;
        public TMP_Text text;
        public Button primary;
        public TMP_Text primaryLabel;
        public Button secondary;
        public TMP_Text secondaryLabel;

        public bool IsOpen => panel.activeSelf;

        public void Show(Sprite face, string line, string primaryText, Action onPrimary, string secondaryText = null, Action onSecondary = null)
        {
            if (face != null) portrait.sprite = face;
            text.text = line;
            Wire(primary, primaryLabel, primaryText, onPrimary);
            Wire(secondary, secondaryLabel, secondaryText, onSecondary);
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }

        public void Hide() => panel.SetActive(false);

        private void Wire(Button b, TMP_Text label, string caption, Action action)
        {
            if (b == null) return;
            b.gameObject.SetActive(caption != null);
            b.onClick.RemoveAllListeners();
            if (caption == null) return;
            label.text = caption;
            b.onClick.AddListener(() =>
            {
                Hide();
                action?.Invoke();
            });
        }
    }
}
