using Fogbound.Core;
using TMPro;
using UnityEngine;

namespace Fogbound.Runtime
{
    public enum PaletteToken { Fog, Mist, Parchment, Ink, Gaslight, Oxblood, Brass, Moss }

    public enum TextRole { Title, Body, BodyItalic, Card }

    /// <summary>Palette + fonts (GDD §15.3). One asset: Assets/_Fogbound/Config/FogboundTheme.asset.</summary>
    [CreateAssetMenu(menuName = "Fogbound/Theme", fileName = "FogboundTheme")]
    public sealed class FogboundTheme : ScriptableObject
    {
        [Header("Palette")]
        public Color fog = Hex(Palette.Fog);
        public Color mist = Hex(Palette.Mist);
        public Color parchment = Hex(Palette.Parchment);
        public Color ink = Hex(Palette.Ink);
        public Color gaslight = Hex(Palette.Gaslight);
        public Color oxblood = Hex(Palette.Oxblood);
        public Color brass = Hex(Palette.Brass);
        public Color moss = Hex(Palette.Moss);

        [Header("Fonts")]
        public TMP_FontAsset title;
        public TMP_FontAsset body;
        public TMP_FontAsset bodyItalic;
        public TMP_FontAsset card;
        [Tooltip("Atkinson Hyperlegible — the easy-read toggle swaps every role to these.")]
        public TMP_FontAsset accessible;
        public TMP_FontAsset accessibleBold;

        [Header("Vietnamese fonts")]
        [Tooltip("Primary faces when the language is Vietnamese (full VI coverage); also the fallbacks of the EN faces.")]
        public TMP_FontAsset viTitle;
        public TMP_FontAsset viBody;
        public TMP_FontAsset viBodyItalic;
        public TMP_FontAsset viCard;
        public TMP_FontAsset viAccessible;
        public TMP_FontAsset viAccessibleBold;

        public Color Get(PaletteToken token) => token switch
        {
            PaletteToken.Fog => fog,
            PaletteToken.Mist => mist,
            PaletteToken.Parchment => parchment,
            PaletteToken.Ink => ink,
            PaletteToken.Gaslight => gaslight,
            PaletteToken.Oxblood => oxblood,
            PaletteToken.Brass => brass,
            PaletteToken.Moss => moss,
            _ => Color.magenta,
        };

        /// <summary>
        /// DECISION: Vietnamese uses its own faces as primaries instead of relying on fallback. The EN faces cover
        /// part of the VI alphabet (Libre Baskerville has "ă" but not "ấ"), so fallback alone would mix two typefaces
        /// inside one word. EN keeps its period faces; the VI faces stay in their fallback lists for typed VI text.
        /// </summary>
        public TMP_FontAsset Font(TextRole role, bool accessibleFont, string lang)
        {
            if (lang == "vi")
            {
                var vi = ViFont(role, accessibleFont);
                if (vi != null) return vi;
            }
            return Font(role, accessibleFont);
        }

        private TMP_FontAsset ViFont(TextRole role, bool accessibleFont)
        {
            if (accessibleFont)
                return role == TextRole.Title && viAccessibleBold != null ? viAccessibleBold : viAccessible;
            return role switch
            {
                TextRole.Title => viTitle,
                TextRole.BodyItalic => viBodyItalic != null ? viBodyItalic : viBody,
                TextRole.Card => viCard,
                _ => viBody,
            };
        }

        public TMP_FontAsset Font(TextRole role, bool accessibleFont)
        {
            if (accessibleFont)
                return role == TextRole.Title && accessibleBold != null ? accessibleBold : accessible != null ? accessible : body;
            return role switch
            {
                TextRole.Title => title,
                TextRole.BodyItalic => bodyItalic != null ? bodyItalic : body,
                TextRole.Card => card,
                _ => body,
            };
        }

        public static Color Hex(Rgba c) => new Color32(c.R, c.G, c.B, c.A);
    }
}
