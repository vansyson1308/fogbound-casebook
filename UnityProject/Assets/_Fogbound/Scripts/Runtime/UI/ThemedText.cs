using Fogbound.Core;
using TMPro;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>Applies role font, palette colour and the player's text size to a TMP label.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class ThemedText : MonoBehaviour
    {
        public TextRole role = TextRole.Body;
        public PaletteToken color = PaletteToken.Ink;
        [Tooltip("Size at text size M, in reference pixels (1080×1920 canvas).")]
        public float baseSize = 44f;
        [Range(0f, 1f)] public float alpha = 1f;
        [Tooltip("Auto-sized labels shrink down to this fraction of the themed size.")]
        [Range(0.2f, 1f)] public float minSizeRatio = 0.6f;

        public void Apply(FogboundTheme theme, SettingsData settings)
        {
            var text = GetComponent<TMP_Text>();
            var font = theme.Font(role, settings.AccessibleFont, settings.Lang);
            if (font != null) text.font = font;
            var size = baseSize * SettingsRules.Scale(settings.TextSize);
            text.fontSize = size;
            if (text.enableAutoSizing)
            {
                // Auto-sized labels (buttons) shrink to fit but never grow past the themed size.
                text.fontSizeMax = size;
                text.fontSizeMin = size * minSizeRatio;
            }
            var c = theme.Get(color);
            c.a = alpha;
            text.color = c;
        }
    }
}
