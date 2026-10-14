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

        public static string UiArt(string name) => EditorPaths.ArtRoot + "/UI/" + name + ".png";

        /// <summary>
        /// Design Bible §15.3 chrome (sprites from tools/make_ui_chrome.py): primary actions (gaslight) are brass
        /// plates with an ink edge; every other button is paper grain with an ink edge, tinted by its palette token.
        /// </summary>
        public Image ButtonPlate(string name, Transform parent, PaletteToken background, float alpha = 1f)
        {
            Image img;
            if (background == PaletteToken.Gaslight)
            {
                img = Image(name, parent, Sprite(UiArt("ui_btn_brass")));
                img.color = new Color(1, 1, 1, alpha);
            }
            else img = Image(name, parent, Sprite(UiArt("ui_btn_paper")), background, alpha);
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.raycastTarget = true;
            return img;
        }

        /// <summary>Ink rule + brass hairline laid over a panel (transparent centre, never catches touches).</summary>
        public Image Frame(Transform parent)
        {
            var frame = Image("Frame", parent, Sprite(UiArt("ui_panel_frame")));
            frame.type = UnityEngine.UI.Image.Type.Sliced;
            Stretch(frame.rectTransform);
            frame.raycastTarget = false;
            return frame;
        }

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
            var bg = ButtonPlate(name, parent, background, bgAlpha);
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

        /// <summary>A label a presenter fills at runtime (marked DynamicText; the preview text is Editor-only).</summary>
        public TextMeshProUGUI Text(string name, Transform parent, TextRole role, PaletteToken color, float size,
            TextAlignmentOptions align = TextAlignmentOptions.Left, string preview = "", string source = "")
        {
            var rt = Rect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = preview;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            rt.gameObject.AddComponent<DynamicText>().source = source;
            var themed = rt.gameObject.AddComponent<ThemedText>();
            themed.role = role;
            themed.color = color;
            themed.baseSize = size;
            themed.Apply(Theme, new Core.SettingsData());
            return tmp;
        }

        /// <summary>A button with an icon (tinted) and an optional localized caption under it.</summary>
        public Button IconButton(string name, Transform parent, Sprite icon, string captionKey, float size,
            PaletteToken iconColor = PaletteToken.Ink, PaletteToken? background = null)
        {
            var bg = background.HasValue
                ? ButtonPlate(name, parent, background.Value)
                : Image(name, parent, null, PaletteToken.Parchment, 0f);
            bg.raycastTarget = true;
            var button = bg.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            Size(button, size, -1, size);
            var img = Image("Icon", bg.transform, icon, iconColor);
            img.preserveAspect = true;
            var irt = img.rectTransform;
            if (captionKey != null)
            {
                Anchor(irt, 0.2f, 0.38f, 0.8f, 0.95f);
                var label = Label("Label", bg.transform, captionKey, TextRole.Body, iconColor, 26);
                Anchor(label.rectTransform, 0f, 0f, 1f, 0.38f);
                label.enableAutoSizing = true;
                label.fontSizeMin = 14;
                label.fontSizeMax = 26;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            else Anchor(irt, 0.15f, 0.15f, 0.85f, 0.85f);
            return button;
        }

        /// <summary>Scroll view with a content child driven by a layout group + ContentSizeFitter.</summary>
        public (ScrollRect scroll, RectTransform content) Scroll(string name, Transform parent, bool vertical, float spacing, int padding)
        {
            var root = Rect(name, parent);
            var scroll = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Stretch(Rect("Viewport", root));
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<UnityEngine.UI.Image>();
            vpImg.color = new Color(0, 0, 0, 0);
            var content = Rect("Content", viewport);
            if (vertical)
            {
                content.anchorMin = new Vector2(0, 1);
                content.anchorMax = new Vector2(1, 1);
                content.pivot = new Vector2(0.5f, 1);
                var v = Column(content, spacing, padding);
                v.childAlignment = TextAnchor.UpperCenter;
            }
            else
            {
                content.anchorMin = new Vector2(0, 0);
                content.anchorMax = new Vector2(0, 1);
                content.pivot = new Vector2(0, 0.5f);
                var h = Row(content, spacing);
                h.childForceExpandWidth = false;
                h.childAlignment = TextAnchor.MiddleLeft;
                h.padding = new RectOffset(padding, padding, padding, padding);
            }
            content.offsetMin = content.offsetMax = Vector2.zero;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.horizontalFit = vertical ? ContentSizeFitter.FitMode.Unconstrained : ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = !vertical;
            scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;
            return (scroll, content);
        }

        /// <summary>TMP input field with a placeholder (localized key, or dynamic when key is null).</summary>
        public TMP_InputField Input(string name, Transform parent, string placeholderKey, float size)
        {
            var bg = ButtonPlate(name, parent, PaletteToken.Parchment);
            var field = bg.gameObject.AddComponent<TMP_InputField>();
            var area = Stretch(Rect("Text Area", bg.transform));
            area.offsetMin = new Vector2(20, 8);
            area.offsetMax = new Vector2(-20, -8);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = placeholderKey != null
                ? Label("Placeholder", area, placeholderKey, TextRole.BodyItalic, PaletteToken.Ink, size, TextAlignmentOptions.Left)
                : Text("Placeholder", area, TextRole.BodyItalic, PaletteToken.Ink, size, TextAlignmentOptions.Left, "", "placeholder");
            placeholder.GetComponent<ThemedText>().alpha = 0.5f;
            placeholder.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(placeholder.rectTransform);
            var text = Text("Text", area, TextRole.Body, PaletteToken.Ink, size, TextAlignmentOptions.Left, "", "player input");
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform);
            field.textViewport = area;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.fontAsset = text.font;
            field.pointSize = size;
            field.lineType = TMP_InputField.LineType.SingleLine;
            return field;
        }

        /// <summary>A full-screen dimmed modal with a centred parchment card; returns (modal root, card).</summary>
        public (GameObject modal, RectTransform card) Modal(string name, Transform parent, Vector2 portraitMin, Vector2 portraitMax, Vector2 landscapeMin, Vector2 landscapeMax)
        {
            var dim = Image(name, parent, null, PaletteToken.Ink, 0.7f);
            dim.raycastTarget = true;
            Stretch(dim.rectTransform);
            var card = Image("Card", dim.transform, Sprite(EditorPaths.ArtRoot + "/UI/ui_paper_tile.png"), PaletteToken.Parchment);
            card.type = UnityEngine.UI.Image.Type.Tiled;
            card.raycastTarget = true;
            var adaptive = card.gameObject.AddComponent<AdaptiveRect>();
            adaptive.portraitMin = portraitMin;
            adaptive.portraitMax = portraitMax;
            adaptive.landscapeMin = landscapeMin;
            adaptive.landscapeMax = landscapeMax;
            adaptive.Apply(false);
            Frame(card.transform);
            return (dim.gameObject, card.rectTransform);
        }

        public static AdaptiveRect Adaptive(Component c, Vector2 pMin, Vector2 pMax, Vector2 lMin, Vector2 lMax, Vector4 insets = default)
        {
            var a = c.gameObject.AddComponent<AdaptiveRect>();
            a.portraitMin = pMin;
            a.portraitMax = pMax;
            a.landscapeMin = lMin;
            a.landscapeMax = lMax;
            a.insets = insets;
            a.Apply(false);
            return a;
        }

        /// <summary>Anchors to the top edge with a fixed height (in reference units).</summary>
        public static RectTransform TopStrip(RectTransform rt, float height, float topOffset = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(0, -topOffset - height);
            rt.offsetMax = new Vector2(0, -topOffset);
            return rt;
        }

        /// <summary>Anchors to the bottom edge with a fixed height.</summary>
        public static RectTransform BottomStrip(RectTransform rt, float height, float bottomOffset = 0)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(0, bottomOffset);
            rt.offsetMax = new Vector2(0, bottomOffset + height);
            return rt;
        }

        /// <summary>Stretches between a top and a bottom margin.</summary>
        public static RectTransform Between(RectTransform rt, float top, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0, bottom);
            rt.offsetMax = new Vector2(0, -top);
            return rt;
        }

        public static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name} has no field '{field}'");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetRefs(Object target, string field, params Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field) ?? throw new System.ArgumentException($"{target.GetType().Name} has no field '{field}'");
            p.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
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
