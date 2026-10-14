using Fogbound.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.EditorTools
{
    /// <summary>Generated widgets shared by the M1 screens (card views, bubbles, toasts, pickers, headers).</summary>
    public static class M1Widgets
    {
        public static string Ui(string file) => $"{EditorPaths.ArtRoot}/UI/{file}.png";
        public static string Chars(string file) => $"{EditorPaths.ArtRoot}/Chars/{file}.png";

        /// <summary>Full-bleed tiled paper background.</summary>
        public static Image Paper(UiFactory ui, Transform parent, string tile = "ui_paper_tile", PaletteToken tint = PaletteToken.Parchment)
        {
            var bg = ui.Image("Background", parent, UiFactory.Sprite(Ui(tile)), tint);
            bg.type = Image.Type.Tiled;
            bg.pixelsPerUnitMultiplier = 0.5f;
            UiFactory.Stretch(bg.rectTransform);
            return bg;
        }

        public static RectTransform SafeRoot(Transform parent)
        {
            var rt = UiFactory.Stretch(UiFactory.Rect("SafeRoot", parent));
            rt.gameObject.AddComponent<SafeArea>();
            return rt;
        }

        /// <summary>Header strip: back button, a title (static key or dynamic), optional extras added by the caller.</summary>
        public static (RectTransform bar, Button back, TMP_Text title) Header(UiFactory ui, Transform parent, string titleKey, float height = 140)
        {
            var bar = UiFactory.TopStrip(UiFactory.Rect("Header", parent), height);
            var row = UiFactory.Row(bar, 20);
            row.childForceExpandWidth = false;
            row.padding = new RectOffset(20, 20, 10, 10);
            var back = ui.Button("Back", bar, "ui.case.back", height - 20, TextRole.Body, 38);
            UiFactory.Size(back, height - 20, 0, 220);
            TMP_Text title = titleKey != null
                ? ui.Label("Title", bar, titleKey, TextRole.Title, PaletteToken.Ink, 64, TextAlignmentOptions.Left)
                : ui.Text("Title", bar, TextRole.Title, PaletteToken.Ink, 64, TextAlignmentOptions.Left, "Title", "title");
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.enableAutoSizing = true;
            title.fontSizeMin = 30;
            title.fontSizeMax = 64;
            UiFactory.Size(title, -1, 1, 0);
            return (bar, back, title);
        }

        /// <summary>Row card: frame, icon, text, star, "new" badge, selection outline.</summary>
        public static CardView CardRow(UiFactory ui, Transform parent, string name = "CardRowTemplate", float height = 210)
        {
            var root = ui.Image(name, parent, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            root.type = Image.Type.Tiled;
            root.raycastTarget = true;
            var rowOutline = root.gameObject.AddComponent<Outline>();
            rowOutline.effectColor = ui.Theme.brass;
            rowOutline.effectDistance = new Vector2(2, -2);
            // No ThemedImage: CardView colours the band by card type on Bind.
            var band = ui.Image("Band", root.transform);
            band.color = ui.Theme.brass;
            var brt = band.rectTransform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = new Vector2(0, 1);
            brt.pivot = new Vector2(0, 0.5f);
            brt.sizeDelta = new Vector2(18, 0);
            UiFactory.Size(root, height);
            var view = root.gameObject.AddComponent<CardView>();
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = root;

            var icon = ui.Image("Icon", root.transform);
            icon.preserveAspect = true;
            var irt = icon.rectTransform;
            irt.anchorMin = new Vector2(0, 0);
            irt.anchorMax = new Vector2(0, 1);
            irt.pivot = new Vector2(0, 0.5f);
            irt.offsetMin = new Vector2(40, 30);
            irt.offsetMax = new Vector2(40 + height - 60, -30);

            var text = ui.Text("Text", root.transform, TextRole.Card, PaletteToken.Ink, 34, TextAlignmentOptions.MidlineLeft, "Card text", "card text");
            var trt = text.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(60 + height - 60, 24);
            trt.offsetMax = new Vector2(-150, -24);
            text.enableAutoSizing = true;
            text.fontSizeMin = 22;
            text.fontSizeMax = 34;

            var star = ui.Image("Star", root.transform, UiFactory.Sprite(Ui("ui_icon_hint")), PaletteToken.Gaslight);
            star.raycastTarget = true;
            star.preserveAspect = true;
            var srt = star.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(1, 0.5f);
            srt.sizeDelta = new Vector2(90, 90);
            srt.anchoredPosition = new Vector2(-80, 0);
            var starButton = star.gameObject.AddComponent<Button>();

            var badge = ui.Text("New", root.transform, TextRole.Card, PaletteToken.Oxblood, 26, TextAlignmentOptions.TopRight, "", "new badge");
            badge.gameObject.GetComponent<DynamicText>().source = "ui.casebook.new";
            UiFactory.Anchor(badge.rectTransform, 0.6f, 0.75f, 0.97f, 0.97f);
            var badgeLoc = badge.gameObject.AddComponent<LocalizedText>();
            badgeLoc.key = "ui.casebook.new";

            var selected = ui.Image("Selected", root.transform, null, PaletteToken.Gaslight, 0.25f);
            UiFactory.Stretch(selected.rectTransform);
            selected.gameObject.SetActive(false);

            Wire(view, root, icon, text, button, starButton, star, badge.gameObject, selected.gameObject);
            view.band = band;
            return view;
        }

        /// <summary>Tile card for the Board and pickers: pin, icon on top, text below.</summary>
        public static CardView CardTile(UiFactory ui, Transform parent, string name = "CardTileTemplate")
        {
            var root = ui.Image(name, parent, UiFactory.Sprite(Ui("ui_card_frame_evidence")));
            root.type = Image.Type.Sliced;
            root.raycastTarget = true;
            var view = root.gameObject.AddComponent<CardView>();
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = root;

            var icon = ui.Image("Icon", root.transform);
            icon.preserveAspect = true;
            UiFactory.Anchor(icon.rectTransform, 0.15f, 0.48f, 0.85f, 0.9f);
            var text = ui.Text("Text", root.transform, TextRole.Card, PaletteToken.Ink, 26, TextAlignmentOptions.Top, "Card text", "card text");
            UiFactory.Anchor(text.rectTransform, 0.1f, 0.06f, 0.9f, 0.46f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 14;
            text.fontSizeMax = 26;
            var pin = ui.Image("Pin", root.transform, UiFactory.Sprite(Ui("ui_pin")));
            pin.preserveAspect = true;
            var prt = pin.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
            prt.sizeDelta = new Vector2(70, 70);
            prt.anchoredPosition = new Vector2(0, -10);
            var selected = ui.Image("Selected", root.transform, null, PaletteToken.Gaslight, 0.3f);
            UiFactory.Stretch(selected.rectTransform);
            selected.gameObject.SetActive(false);
            Wire(view, root, icon, text, button, null, null, null, selected.gameObject);
            return view;
        }

        private static void Wire(CardView view, Image frame, Image icon, TMP_Text text, Button button, Button star, Image starIcon, GameObject badge, GameObject selected)
        {
            view.frame = frame;
            view.icon = icon;
            view.text = text;
            view.button = button;
            view.starButton = star;
            view.starIcon = starIcon;
            view.newBadge = badge;
            view.selected = selected;
            view.evidenceFrame = UiFactory.Sprite(Ui("ui_card_frame_evidence"));
            view.testimonyFrame = UiFactory.Sprite(Ui("ui_card_frame_testimony"));
            view.deductionFrame = UiFactory.Sprite(Ui("ui_card_frame_deduction"));
            view.reportFrame = UiFactory.Sprite(Ui("ui_card_frame_report"));
        }

        /// <summary>Hattie's bubble: portrait + line + two buttons, docked above the bottom bar.</summary>
        public static SpeechBubble Bubble(UiFactory ui, Transform parent, string face, float bottom)
        {
            var panel = ui.Image("HattieBubble", parent, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            panel.type = Image.Type.Tiled;
            panel.raycastTarget = true;
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = ui.Theme.brass;
            outline.effectDistance = new Vector2(4, -4);
            UiFactory.Adaptive(panel, new Vector2(0.03f, 0f), new Vector2(0.97f, 0f), new Vector2(0.25f, 0f), new Vector2(0.75f, 0f));
            var rt = panel.rectTransform;
            var a = panel.GetComponent<AdaptiveRect>();
            a.insets = new Vector4(0, bottom, 0, -(bottom + 380));
            a.Apply(false);

            var bubble = panel.gameObject.AddComponent<SpeechBubble>();
            bubble.panel = panel.gameObject;
            var portrait = ui.Image("Portrait", panel.transform, UiFactory.Sprite(Chars(face)));
            portrait.preserveAspect = true;
            UiFactory.Anchor(portrait.rectTransform, 0.02f, 0.05f, 0.25f, 0.95f);
            bubble.portrait = portrait;
            var text = ui.Text("Text", panel.transform, TextRole.Body, PaletteToken.Ink, 38, TextAlignmentOptions.TopLeft, "Hattie says…", "hint / tutorial line");
            UiFactory.Anchor(text.rectTransform, 0.27f, 0.32f, 0.97f, 0.93f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 22;
            text.fontSizeMax = 38;
            bubble.text = text;
            var row = UiFactory.Anchor(UiFactory.Rect("Buttons", panel.transform), 0.27f, 0.04f, 0.97f, 0.29f);
            UiFactory.Row(row, 16);
            bubble.primary = DynButton(ui, row, "Primary", PaletteToken.Gaslight, out bubble.primaryLabel);
            bubble.secondary = DynButton(ui, row, "Secondary", PaletteToken.Mist, out bubble.secondaryLabel);
            panel.gameObject.SetActive(false);
            return bubble;
        }

        /// <summary>A parchment button whose caption is set at runtime.</summary>
        public static Button DynButton(UiFactory ui, Transform parent, string name, PaletteToken bg, out TMP_Text label, float height = 110, float fontSize = 34)
        {
            var img = ui.Image(name, parent, null, bg, 1f);
            img.raycastTarget = true;
            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = ui.Theme.brass;
            outline.effectDistance = new Vector2(3, -3);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            UiFactory.Size(b, height);
            var t = ui.Text("Label", img.transform, TextRole.Body, PaletteToken.Ink, fontSize, TextAlignmentOptions.Center, name, "button caption");
            t.enableAutoSizing = true;
            t.fontSizeMin = fontSize * 0.6f;
            t.fontSizeMax = fontSize;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var trt = UiFactory.Stretch(t.rectTransform);
            trt.offsetMin = new Vector2(12, 4);
            trt.offsetMax = new Vector2(-12, -4);
            label = t;
            return b;
        }

        public static Toast ToastStrip(UiFactory ui, Transform parent, float top)
        {
            var holder = UiFactory.Stretch(UiFactory.Rect("Toast", parent));
            var toast = holder.gameObject.AddComponent<Toast>();
            var panel = ui.Image("Panel", holder, null, PaletteToken.Ink, 0.88f);
            UiFactory.Adaptive(panel, new Vector2(0.05f, 1f), new Vector2(0.95f, 1f), new Vector2(0.25f, 1f), new Vector2(0.75f, 1f), new Vector4(0, -(top + 150), 0, top));
            var text = ui.Text("Text", panel.transform, TextRole.Body, PaletteToken.Parchment, 36, TextAlignmentOptions.Center, "", "toast message");
            var trt = UiFactory.Stretch(text.rectTransform);
            trt.offsetMin = new Vector2(20, 10);
            trt.offsetMax = new Vector2(-20, -10);
            text.enableAutoSizing = true;
            text.fontSizeMin = 20;
            text.fontSizeMax = 36;
            toast.panel = panel.gameObject;
            toast.text = text;
            panel.gameObject.SetActive(false);
            return toast;
        }

        public static CardPicker Picker(UiFactory ui, Transform parent)
        {
            var (modal, card) = ui.Modal("CardPicker", parent, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f), new Vector2(0.2f, 0.06f), new Vector2(0.8f, 0.94f));
            var picker = modal.AddComponent<CardPicker>();
            picker.panel = modal;
            picker.title = ui.Text("Title", card, TextRole.Title, PaletteToken.Ink, 56, TextAlignmentOptions.Center, "Which card?", "picker title");
            UiFactory.TopStrip(picker.title.rectTransform, 110, 10);
            var (scroll, content) = ui.Scroll("List", card, true, 14, 20);
            UiFactory.Between((RectTransform)scroll.transform, 130, 150);
            picker.content = content;
            picker.template = CardRow(ui, content);
            picker.template.gameObject.SetActive(false);
            var cancel = ui.Button("Cancel", card, "ui.common.cancel", 110, TextRole.Body, 36);
            UiFactory.BottomStrip((RectTransform)cancel.transform, 110, 20);
            var crt = (RectTransform)cancel.transform;
            crt.anchorMin = new Vector2(0.3f, 0);
            crt.anchorMax = new Vector2(0.7f, 0);
            picker.cancel = cancel;
            modal.SetActive(false);
            return picker;
        }
    }
}
