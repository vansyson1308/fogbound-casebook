using System.Collections.Generic;
using System.IO;
using Fogbound.Runtime;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.EditorTools
{
    /// <summary>Small helpers to build uGUI hierarchies from code (screens are generated, never hand-edited YAML).</summary>
    public sealed class UiFactory
    {
        private readonly IReadOnlyDictionary<string, string> _preview;

        public UiFactory(FogboundTheme theme)
        {
            Theme = theme;
            var en = Path.Combine(EditorPaths.Content, "strings", "en", "ui.json");
            _preview = File.Exists(en)
                ? JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(en))
                : new Dictionary<string, string>();
        }

        public FogboundTheme Theme { get; }

        /// <summary>44 pt on the smallest supported layout (landscape phone ≈ 0.4 pt per reference unit).</summary>
        public const float MinTouchHeight = 110f;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Anchor(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
        {
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Sprite Sprite(string assetPath)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (s == null) Debug.LogWarning("[ui] missing sprite " + assetPath);
            return s;
        }

        /// <summary>Full-bleed art that covers its parent without distortion.</summary>
        public Image Cover(string name, Transform parent, Sprite sprite)
        {
            var rt = Rect(name, parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            var fitter = rt.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite != null ? sprite.rect.width / sprite.rect.height : 1f;
            return img;
        }

        public Image Image(string name, Transform parent, Sprite sprite = null, PaletteToken? tint = null, float alpha = 1f)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            if (tint.HasValue)
            {
                var themed = rt.gameObject.AddComponent<ThemedImage>();
                themed.color = tint.Value;
                themed.alpha = alpha;
                themed.Apply(Theme);
            }
            return img;
        }

        /// <summary>A localized label; the EN text is baked in only as an Editor preview.</summary>
        public TextMeshProUGUI Label(string name, Transform parent, string key, TextRole role, PaletteToken color, float size,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = _preview.TryGetValue(key, out var preview) ? preview : key;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            var loc = rt.gameObject.AddComponent<LocalizedText>();
            loc.table = "ui";
            loc.key = key;
            var themed = rt.gameObject.AddComponent<ThemedText>();
            themed.role = role;
            themed.color = color;
            themed.baseSize = size;
            themed.Apply(Theme, new Core.SettingsData());
            return tmp;
        }

        /// <summary>Parchment button with a brass edge and a localized label.</summary>
        public Button Button(string name, Transform parent, string key, float height, TextRole role, float fontSize,
            PaletteToken background = PaletteToken.Parchment, PaletteToken foreground = PaletteToken.Ink, float bgAlpha = 0.94f)
        {
            var bg = Image(name, parent, null, background, bgAlpha);
            bg.raycastTarget = true;
            var outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = Theme.brass;
            outline.effectDistance = new Vector2(3, -3);
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            var colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.8f, 0.7f);
            button.colors = colors;
            var layout = bg.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = Mathf.Min(height, MinTouchHeight);
            layout.preferredHeight = height;
            var label = Label("Label", bg.transform, key, role, foreground, fontSize);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = fontSize * 0.6f;
            var lrt = Stretch(label.rectTransform);
            lrt.offsetMin = new Vector2(16, 4);
            lrt.offsetMax = new Vector2(-16, -4);
            return button;
        }

        public static VerticalLayoutGroup Column(RectTransform rt, float spacing, int padding = 0)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup Row(RectTransform rt, float spacing)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            return h;
        }

        public static LayoutElement Size(Component c, float preferredHeight = -1, float flexibleWidth = -1, float preferredWidth = -1)
        {
            // TryGetComponent: in the Editor a missing GetComponent result is a "fake null" that defeats ??.
            if (!c.TryGetComponent<LayoutElement>(out var le)) le = c.gameObject.AddComponent<LayoutElement>();
            if (preferredHeight >= 0) { le.preferredHeight = preferredHeight; le.minHeight = preferredHeight; }
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            if (preferredWidth >= 0) le.preferredWidth = preferredWidth;
            return le;
        }
    }
}
