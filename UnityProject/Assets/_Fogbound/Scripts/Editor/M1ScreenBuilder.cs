using System.IO;
using System.Linq;
using Fogbound.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Fogbound.EditorTools.M1Widgets;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Generates the M1 screen prefabs and the ScreenCatalog / ArtCatalog assets. Layout lives here as C#.
    /// Run: Fogbound/Build/Rebuild All Screens (also rebuilds the M0 screens and the Boot scene).
    /// </summary>
    public static class M1ScreenBuilder
    {
        public const string ScreenCatalogPath = EditorPaths.ConfigRoot + "/ScreenCatalog.asset";
        public const string ArtCatalogPath = EditorPaths.ConfigRoot + "/ArtCatalog.asset";
        private const float TopBar = 140;
        private const float TabBar = 170;

        [MenuItem("Fogbound/Build/Rebuild All Screens", priority = 61)]
        public static void BuildAll()
        {
            var theme = ProjectAssets.Theme;
            BuildArtCatalog();
            var ui = new UiFactory(theme);
            Directory.CreateDirectory(EditorPaths.ScreensRoot);
            var screens = LoadOrCreate<ScreenCatalog>(ScreenCatalogPath);
            screens.caseSelect = Save<CaseSelectScreen>(BuildCaseSelect(ui));
            screens.briefing = Save<BriefingScreen>(BuildBriefing(ui));
            screens.caseScreen = Save<CaseScreen>(BuildCase(ui));
            screens.suspect = Save<SuspectScreen>(BuildSuspect(ui));
            screens.accusation = Save<AccusationScreen>(BuildAccusation(ui));
            screens.verdict = Save<VerdictScreen>(BuildVerdict(ui));
            M3ScreenBuilder.BuildInto(ui, screens);
            EditorUtility.SetDirty(screens);
            AssetDatabase.SaveAssets();
            M0ScreenBuilder.BuildAll(); // Title/Settings + Boot scene (wires the catalogs)
            screens = AssetDatabase.LoadAssetAtPath<ScreenCatalog>(ScreenCatalogPath);
            screens.title = AssetDatabase.LoadAssetAtPath<GameObject>(M0ScreenBuilder.TitlePath).GetComponent<TitleScreen>();
            screens.settings = AssetDatabase.LoadAssetAtPath<GameObject>(M0ScreenBuilder.SettingsPath).GetComponent<SettingsScreen>();
            EditorUtility.SetDirty(screens);
            AssetDatabase.SaveAssets();
            Debug.Log("[build] all screens rebuilt");
        }

        [MenuItem("Fogbound/Art/Build Art Catalog", priority = 22)]
        public static void BuildArtCatalog()
        {
            var catalog = LoadOrCreate<ArtCatalog>(ArtCatalogPath);
            catalog.entries = AssetDatabase.FindAssets("t:Sprite", new[] { EditorPaths.ArtRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".png"))
                .Distinct()
                .OrderBy(p => p)
                .Select(p => new ArtCatalog.Entry { id = Path.GetFileNameWithoutExtension(p), sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p) })
                .Where(e => e.sprite != null)
                .ToList();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[art] catalog: {catalog.entries.Count} sprites");
        }

        // ---------------- Case select ----------------

        private static GameObject BuildCaseSelect(UiFactory ui)
        {
            var root = Root("CaseSelectScreen");
            var screen = root.gameObject.AddComponent<CaseSelectScreen>();
            ui.Cover("Background", root, UiFactory.Sprite(EditorPaths.ArtRoot + "/Scenes/scene_map_ch1.png"));
            UiFactory.Stretch(ui.Image("Scrim", root, null, PaletteToken.Fog, 0.35f).rectTransform);
            var safe = SafeRoot(root);
            var (bar, back, _) = Header(ui, safe, "ui.cases.title");
            bar.Find("Title").GetComponent<ThemedText>().color = PaletteToken.Parchment;

            var list = UiFactory.Rect("Doors", safe);
            UiFactory.Adaptive(list, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.8f), new Vector2(0.55f, 0.08f), new Vector2(0.95f, 0.85f));
            var col = UiFactory.Column(list, 30);
            col.childAlignment = TextAnchor.MiddleCenter;
            var door = ui.Image("DoorTemplate", list, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            door.type = Image.Type.Tiled;
            door.raycastTarget = true;
            var outline = door.gameObject.AddComponent<Outline>();
            outline.effectColor = ui.Theme.brass;
            outline.effectDistance = new Vector2(4, -4);
            var doorButton = door.gameObject.AddComponent<Button>();
            UiFactory.Size(doorButton, 240);
            UiFactory.Anchor(ui.Text("Number", door.transform, TextRole.Card, PaletteToken.Oxblood, 32, TextAlignmentOptions.TopLeft, "Case 1", "case number").rectTransform, 0.05f, 0.62f, 0.7f, 0.92f);
            var title = ui.Text("Title", door.transform, TextRole.Title, PaletteToken.Ink, 54, TextAlignmentOptions.MidlineLeft, "The Clockmaker's Last Hour", "case title");
            UiFactory.Anchor(title.rectTransform, 0.05f, 0.25f, 0.78f, 0.7f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 28;
            title.fontSizeMax = 54;
            UiFactory.Anchor(ui.Text("Status", door.transform, TextRole.BodyItalic, PaletteToken.Moss, 30, TextAlignmentOptions.BottomLeft, "In progress", "status").rectTransform, 0.05f, 0.06f, 0.7f, 0.3f);
            var badge = ui.Image("Badge", door.transform);
            badge.preserveAspect = true;
            UiFactory.Anchor(badge.rectTransform, 0.78f, 0.1f, 0.97f, 0.9f);
            door.gameObject.SetActive(false);

            UiFactory.SetRef(screen, "doors", list);
            UiFactory.SetRef(screen, "doorTemplate", doorButton);
            UiFactory.SetRef(screen, "back", back);
            Watch(root);
            return root.gameObject;
        }

        // ---------------- Briefing ----------------

        private static GameObject BuildBriefing(UiFactory ui)
        {
            var root = Root("BriefingScreen");
            var screen = root.gameObject.AddComponent<BriefingScreen>();
            UiFactory.Stretch(ui.Image("Background", root, null, PaletteToken.Fog).rectTransform);
            var safe = SafeRoot(root);
            var (_, back, _) = Header(ui, safe, null);
            ((RectTransform)back.transform.parent).Find("Title").gameObject.SetActive(false);

            var paper = ui.Image("Newspaper", safe, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            paper.type = Image.Type.Tiled;
            UiFactory.Adaptive(paper, new Vector2(0.04f, 0.4f), new Vector2(0.96f, 0.92f), new Vector2(0.03f, 0.04f), new Vector2(0.55f, 0.86f));
            var mast = ui.Image("Masthead", paper.transform, UiFactory.Sprite(Ui("ui_masthead_gazette")));
            mast.preserveAspect = true;
            UiFactory.Anchor(mast.rectTransform, 0.1f, 0.78f, 0.9f, 0.98f);
            var headline = ui.Text("Headline", paper.transform, TextRole.Title, PaletteToken.Ink, 62, TextAlignmentOptions.Center, "CLOCKMAKER FOUND DEAD", "case headline");
            UiFactory.Anchor(headline.rectTransform, 0.05f, 0.6f, 0.95f, 0.78f);
            headline.enableAutoSizing = true;
            headline.fontSizeMin = 30;
            headline.fontSizeMax = 62;
            var engraving = ui.Image("Engraving", paper.transform);
            engraving.preserveAspect = true;
            UiFactory.Anchor(engraving.rectTransform, 0.05f, 0.05f, 0.42f, 0.58f);
            var summary = ui.Text("Summary", paper.transform, TextRole.Body, PaletteToken.Ink, 34, TextAlignmentOptions.TopLeft, "Summary…", "case summary");
            UiFactory.Anchor(summary.rectTransform, 0.45f, 0.05f, 0.95f, 0.58f);
            summary.enableAutoSizing = true;
            summary.fontSizeMin = 20;
            summary.fontSizeMax = 34;

            var gull = ui.Image("Gully", safe, null, PaletteToken.Ink, 0.85f);
            UiFactory.Adaptive(gull, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.38f), new Vector2(0.58f, 0.3f), new Vector2(0.97f, 0.86f));
            var gullPortrait = ui.Image("Portrait", gull.transform, UiFactory.Sprite(Chars("char_gully_neutral")));
            gullPortrait.preserveAspect = true;
            UiFactory.Adaptive(gullPortrait, new Vector2(0.02f, 0.05f), new Vector2(0.3f, 0.95f), new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.97f));
            var gullLine = ui.Text("Line", gull.transform, TextRole.Body, PaletteToken.Parchment, 40, TextAlignmentOptions.MidlineLeft, "Every clock stopped at twenty to ten…", "briefing line");
            UiFactory.Adaptive(gullLine, new Vector2(0.33f, 0.05f), new Vector2(0.97f, 0.95f), new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.43f));
            gullLine.enableAutoSizing = true;
            gullLine.fontSizeMin = 22;
            gullLine.fontSizeMax = 40;

            var advanceImg = ui.Image("Advance", safe, null, PaletteToken.Ink, 0f);
            advanceImg.raycastTarget = true;
            UiFactory.Between(advanceImg.rectTransform, TopBar, 0);
            var advance = advanceImg.gameObject.AddComponent<Button>();
            var tap = ui.Label("TapHint", advanceImg.transform, "ui.briefing.tap", TextRole.BodyItalic, PaletteToken.Mist, 32);
            UiFactory.BottomStrip(tap.rectTransform, 70, 30);

            var take = ui.Button("Take", safe, "ui.briefing.take", 140, TextRole.Title, 56, PaletteToken.Gaslight);
            UiFactory.Adaptive(take, new Vector2(0.2f, 0.02f), new Vector2(0.8f, 0.02f), new Vector2(0.62f, 0.06f), new Vector2(0.94f, 0.06f), new Vector4(0, 0, 0, -140));

            UiFactory.SetRef(screen, "headline", headline);
            UiFactory.SetRef(screen, "summary", summary);
            UiFactory.SetRef(screen, "engraving", engraving);
            UiFactory.SetRef(screen, "gullPanel", gull.gameObject);
            UiFactory.SetRef(screen, "gullPortrait", gullPortrait);
            UiFactory.SetRef(screen, "gullLine", gullLine);
            UiFactory.SetRef(screen, "tapHint", tap.gameObject);
            UiFactory.SetRef(screen, "advance", advance);
            UiFactory.SetRef(screen, "take", take);
            UiFactory.SetRef(screen, "back", back);
            Watch(root);
            return root.gameObject;
        }

        // ---------------- Case shell + tabs ----------------

        private static GameObject BuildCase(UiFactory ui)
        {
            var root = Root("CaseScreen");
            var screen = root.gameObject.AddComponent<CaseScreen>();
            UiFactory.Stretch(ui.Image("Background", root, null, PaletteToken.Fog).rectTransform);
            var safe = SafeRoot(root);

            // Top bar
            var bar = ui.Image("TopBar", safe, UiFactory.Sprite(Ui("ui_leather_cover")), PaletteToken.Ink, 1f);
            bar.type = Image.Type.Tiled;
            UiFactory.TopStrip(bar.rectTransform, TopBar);
            var row = UiFactory.Row(bar.rectTransform, 16);
            row.childForceExpandWidth = false;
            row.padding = new RectOffset(16, 16, 10, 10);
            var back = ui.Button("Back", bar.transform, "ui.case.back", TopBar - 20, TextRole.Body, 34);
            UiFactory.Size(back, TopBar - 20, 0, 180);
            var title = ui.Text("Title", bar.transform, TextRole.Title, PaletteToken.Parchment, 48, TextAlignmentOptions.MidlineLeft, "The Clockmaker's Last Hour", "case title");
            // One line, never broken mid-word: shrink to half size, then ellipsis (QC M6: "Clockmaker' / s").
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.enableAutoSizing = true;
            title.GetComponent<ThemedText>().minSizeRatio = 0.5f;
            title.GetComponent<ThemedText>().Apply(ui.Theme, new Fogbound.Core.SettingsData());
            UiFactory.Size(title, -1, 1, 0);
            var questions = ui.Text("Questions", bar.transform, TextRole.Card, PaletteToken.Gaslight, 30, TextAlignmentOptions.Center, "Questions 0 / 22", "question counter");
            questions.enableAutoSizing = true;
            questions.fontSizeMin = 18;
            questions.fontSizeMax = 30;
            questions.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.Size(questions, -1, 0, 300);
            var hint = ui.Image("Hint", bar.transform, UiFactory.Sprite(Chars("char_hattie_neutral")));
            hint.preserveAspect = true;
            hint.raycastTarget = true;
            var hintButton = hint.gameObject.AddComponent<Button>();
            UiFactory.Size(hint, TopBar - 20, 0, TopBar - 20);
            var menu = ui.IconButton("Menu", bar.transform, UiFactory.Sprite(Ui("ui_icon_menu")), null, TopBar - 20, PaletteToken.Parchment);

            // Content
            var content = UiFactory.Between(UiFactory.Rect("Content", safe), TopBar, TabBar);
            var scenePanel = UiFactory.Stretch(UiFactory.Rect("ScenePanel", content));
            var suspectsPanel = UiFactory.Stretch(UiFactory.Rect("SuspectsPanel", content));
            var casebookPanel = UiFactory.Stretch(UiFactory.Rect("CasebookPanel", content));
            var boardPanel = UiFactory.Stretch(UiFactory.Rect("BoardPanel", content));
            var sceneTab = BuildSceneTab(ui, scenePanel);
            var suspectsTab = BuildSuspectsTab(ui, suspectsPanel);
            var casebookTab = BuildCasebookTab(ui, casebookPanel);
            var boardTab = BuildBoardTab(ui, boardPanel);

            // Tab bar
            var tabs = ui.Image("TabBar", safe, UiFactory.Sprite(Ui("ui_leather_cover")), PaletteToken.Ink, 1f);
            tabs.type = Image.Type.Tiled;
            UiFactory.BottomStrip(tabs.rectTransform, TabBar);
            UiFactory.Row(tabs.rectTransform, 0);
            var tabDefs = new[] { ("scene", "ui_icon_scene"), ("suspects", "ui_icon_suspects"), ("casebook", "ui_icon_casebook"), ("board", "ui_icon_board") };
            var tabButtons = new Object[4];
            var tabMarkers = new Object[4];
            for (var i = 0; i < tabDefs.Length; i++)
            {
                var (id, icon) = tabDefs[i];
                var b = ui.IconButton("Tab_" + id, tabs.transform, UiFactory.Sprite(Ui(icon)), "ui.tab." + id, TabBar, PaletteToken.Parchment);
                UiFactory.Size(b, TabBar, 1, 0);
                b.gameObject.AddComponent<TutorialTarget>().id = "tab:" + id;
                var marker = ui.Image("Marker", b.transform, null, PaletteToken.Mist);
                UiFactory.TopStrip(marker.rectTransform, 8);
                tabButtons[i] = b;
                tabMarkers[i] = marker;
            }

            // Accuse (wax seal) + glow
            var accuseRoot = UiFactory.Rect("Accuse", safe);
            accuseRoot.anchorMin = accuseRoot.anchorMax = new Vector2(1, 0);
            accuseRoot.pivot = new Vector2(1, 0);
            accuseRoot.sizeDelta = new Vector2(230, 230);
            accuseRoot.anchoredPosition = new Vector2(-24, TabBar + 24);
            accuseRoot.gameObject.AddComponent<TutorialTarget>().id = "accuse";
            var glow = ui.Image("Glow", accuseRoot, null, PaletteToken.Gaslight, 0.6f);
            var grt = UiFactory.Stretch(glow.rectTransform);
            grt.offsetMin = new Vector2(-18, -18);
            grt.offsetMax = new Vector2(18, 18);
            var seal = ui.Image("Seal", accuseRoot, UiFactory.Sprite(Ui("ui_wax_seal")));
            seal.preserveAspect = true;
            seal.raycastTarget = true;
            UiFactory.Stretch(seal.rectTransform);
            var accuse = seal.gameObject.AddComponent<Button>();
            var accuseLabel = ui.Label("Label", seal.transform, "ui.case.accuse", TextRole.Title, PaletteToken.Parchment, 40);
            UiFactory.Stretch(accuseLabel.rectTransform);

            var hattie = Bubble(ui, safe, "char_hattie_smile", TabBar + 20);
            var toast = ToastStrip(ui, safe, TopBar + 140); // below the scene bar / board help line
            toast.avoid = hattie.panel.GetComponent<RectTransform>(); // toasts stack above tutorials, never in their band
            var pointer = ui.Image("Pointer", safe, UiFactory.Sprite(Ui("ui_pin")));
            pointer.preserveAspect = true;
            pointer.rectTransform.sizeDelta = new Vector2(110, 110);
            pointer.rectTransform.pivot = new Vector2(0.5f, 0f);

            UiFactory.SetRef(screen, "title", title);
            UiFactory.SetRef(screen, "questions", questions);
            UiFactory.SetRef(screen, "back", back);
            UiFactory.SetRef(screen, "hint", hintButton);
            UiFactory.SetRef(screen, "menu", menu);
            UiFactory.SetRef(screen, "accuse", accuse);
            UiFactory.SetRef(screen, "accuseGlow", glow);
            UiFactory.SetRefs(screen, "tabButtons", tabButtons);
            UiFactory.SetRefs(screen, "tabMarkers", tabMarkers);
            UiFactory.SetRefs(screen, "tabPanels", scenePanel.gameObject, suspectsPanel.gameObject, casebookPanel.gameObject, boardPanel.gameObject);
            UiFactory.SetRef(screen, "sceneTab", sceneTab);
            UiFactory.SetRef(screen, "suspectsTab", suspectsTab);
            UiFactory.SetRef(screen, "casebookTab", casebookTab);
            UiFactory.SetRef(screen, "boardTab", boardTab);
            UiFactory.SetRef(screen, "hattie", hattie);
            UiFactory.SetRef(screen, "toast", toast);
            UiFactory.SetRef(screen, "pointer", pointer.rectTransform);
            UiFactory.SetRef(screen, "cardDetail", CardDetailModal(ui, root));
            Watch(root);
            return root.gameObject;
        }

        /// <summary>Casebook card detail: big card left/top, source + linked deductions, star, Show to… suspects.</summary>
        private static CardDetailView CardDetailModal(UiFactory ui, RectTransform root)
        {
            var (modal, card) = ui.Modal("CardDetail", root, new Vector2(0.04f, 0.1f), new Vector2(0.96f, 0.9f), new Vector2(0.14f, 0.06f), new Vector2(0.86f, 0.94f));
            var view = modal.AddComponent<CardDetailView>();
            view.panel = modal;

            var tileHolder = UiFactory.Rect("CardHolder", card);
            UiFactory.Adaptive(tileHolder, new Vector2(0.22f, 0.56f), new Vector2(0.78f, 0.97f), new Vector2(0.03f, 0.2f), new Vector2(0.36f, 0.95f));
            var tile = CardTile(ui, tileHolder, "Card");
            UiFactory.Stretch((RectTransform)tile.transform);
            tile.transform.Find("Pin").gameObject.SetActive(false);
            tile.text.GetComponent<ThemedText>().baseSize = 34;

            var info = UiFactory.Rect("Info", card);
            UiFactory.Adaptive(info, new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.55f), new Vector2(0.4f, 0.32f), new Vector2(0.96f, 0.95f));
            var source = ui.Text("Source", info, TextRole.BodyItalic, PaletteToken.Fog, 36, TextAlignmentOptions.TopLeft, "Found at the scene: The workshop", "card source");
            UiFactory.Anchor(source.rectTransform, 0, 0.55f, 1, 1);
            var linked = ui.Text("Linked", info, TextRole.Body, PaletteToken.Ink, 34, TextAlignmentOptions.TopLeft, "Used in your deductions:", "linked deductions");
            UiFactory.Anchor(linked.rectTransform, 0, 0, 1, 0.52f);
            foreach (var t in new[] { source, linked })
            {
                t.enableAutoSizing = true;
                t.GetComponent<ThemedText>().minSizeRatio = 0.6f;
                t.overflowMode = TextOverflowModes.Ellipsis;
            }

            var showGroup = UiFactory.Rect("ShowTo", card);
            UiFactory.Adaptive(showGroup, new Vector2(0.04f, 0.14f), new Vector2(0.96f, 0.26f), new Vector2(0.4f, 0.17f), new Vector2(0.96f, 0.3f));
            var showLabel = ui.Label("Label", showGroup, "ui.card.showTo", TextRole.Body, PaletteToken.Ink, 32, TextAlignmentOptions.MidlineLeft);
            UiFactory.Anchor(showLabel.rectTransform, 0, 0, 0.24f, 1);
            showLabel.enableAutoSizing = true;
            var (scroll, content) = ui.Scroll("Suspects", showGroup, false, 12, 4);
            UiFactory.Anchor((RectTransform)scroll.transform, 0.25f, 0, 1, 1);
            // Chips grow to their name (like the suggested-question chips) instead of shrinking long names.
            var template = DynButton(ui, content, "SuspectTemplate", PaletteToken.Mist, out var templateLabel, 100, 30);
            template.GetComponent<LayoutElement>().minWidth = 160;
            templateLabel.enableAutoSizing = false;
            var fit = template.gameObject.AddComponent<HorizontalLayoutGroup>();
            fit.padding = new RectOffset(24, 24, 10, 10);
            fit.childControlWidth = true;
            fit.childControlHeight = true;
            template.gameObject.SetActive(false);

            var buttons = UiFactory.Rect("Buttons", card);
            UiFactory.Adaptive(buttons, new Vector2(0.06f, 0.025f), new Vector2(0.94f, 0.12f), new Vector2(0.4f, 0.04f), new Vector2(0.96f, 0.15f));
            UiFactory.Row(buttons, 20);
            var star = DynButton(ui, buttons, "Star", PaletteToken.Parchment, out var starLabel, 110, 34);
            var close = ui.Button("Close", buttons, "ui.common.close", 110, TextRole.Body, 34, PaletteToken.Gaslight);

            view.card = tile;
            view.source = source;
            view.linked = linked;
            view.star = star;
            view.starLabel = starLabel;
            view.close = close;
            view.showToGroup = showGroup.gameObject;
            view.showTo = content;
            view.suspectTemplate = template;
            modal.SetActive(false);
            return view;
        }

        private static SceneTab BuildSceneTab(UiFactory ui, RectTransform panel)
        {
            var tab = panel.gameObject.AddComponent<SceneTab>();
            var top = ui.Image("SceneBar", panel, null, PaletteToken.Fog, 1f);
            UiFactory.TopStrip(top.rectTransform, 120);
            var topRow = UiFactory.Row(top.rectTransform, 12);
            topRow.childForceExpandWidth = false;
            topRow.padding = new RectOffset(12, 12, 10, 10);
            var sceneButtons = UiFactory.Rect("Scenes", top.transform);
            UiFactory.Row(sceneButtons, 10).childForceExpandWidth = false;
            UiFactory.Size(sceneButtons, -1, 1, 0);
            var sceneButton = DynButton(ui, sceneButtons, "SceneButtonTemplate", PaletteToken.Parchment, out _, 96, 30);
            UiFactory.Size(sceneButton, 96, 0, 260);
            sceneButton.gameObject.SetActive(false);
            var clues = ui.Text("Clues", top.transform, TextRole.Card, PaletteToken.Parchment, 30, TextAlignmentOptions.Center, "Clues found 0/9", "clues found");
            UiFactory.Size(clues, -1, 0, 260);
            var list = ui.IconButton("ListClues", top.transform, UiFactory.Sprite(Ui("ui_icon_magnifier")), "ui.scene.list", 100, PaletteToken.Parchment);
            UiFactory.Size(list, 100, 0, 150);

            var (scroll, _) = ui.Scroll("Panorama", panel, false, 0, 0);
            var srt = UiFactory.Between((RectTransform)scroll.transform, 120, 0);
            var viewport = scroll.viewport;
            Object.DestroyImmediate(scroll.content.gameObject);
            var sceneRoot = UiFactory.Rect("SceneRoot", viewport);
            sceneRoot.anchorMin = sceneRoot.anchorMax = sceneRoot.pivot = new Vector2(0.5f, 0.5f);
            sceneRoot.sizeDelta = new Vector2(1536, 1024);
            scroll.content = sceneRoot;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var sceneImage = ui.Image("SceneImage", sceneRoot, UiFactory.Sprite(EditorPaths.ArtRoot + "/Scenes/scene_c01_shop.png"));
            UiFactory.Stretch(sceneImage.rectTransform);
            // Atmosphere sits on the viewport (it does not scroll) and never takes taps from hotspots.
            AtmosphereBuilder.Glow(viewport, new Vector2(-0.1f, -0.1f), new Vector2(1.1f, 1.1f), 0.12f);
            AtmosphereBuilder.Fog(viewport, 0.32f, 3.4f);

            var hs = ui.Image("HotspotTemplate", sceneRoot, null, PaletteToken.Gaslight, 0f);
            hs.raycastTarget = true;
            hs.gameObject.AddComponent<Button>();
            var overlay = ui.Image("Overlay", hs.transform);
            overlay.preserveAspect = true;
            overlay.raycastTarget = false;
            UiFactory.Stretch(overlay.rectTransform);
            var found = ui.Image("Found", hs.transform, UiFactory.Sprite(Ui("ui_icon_magnifier")), PaletteToken.Moss, 0.85f);
            found.preserveAspect = true;
            var frt = found.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(1, 1);
            frt.sizeDelta = new Vector2(56, 56);
            frt.anchoredPosition = new Vector2(-20, -20);
            found.gameObject.SetActive(false);
            hs.gameObject.SetActive(false);

            var sparkle = ui.Image("Sparkle", sceneRoot, UiFactory.Sprite(Ui("ui_icon_magnifier")), PaletteToken.Gaslight);
            sparkle.preserveAspect = true;
            sparkle.rectTransform.sizeDelta = new Vector2(130, 130);

            // Close-up
            var (closeUp, card) = ui.Modal("CloseUp", panel, new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.9f), new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.94f));
            var icon = ui.Image("Icon", card);
            icon.preserveAspect = true;
            UiFactory.Anchor(icon.rectTransform, 0.1f, 0.42f, 0.9f, 0.95f);
            var text = ui.Text("Text", card, TextRole.Body, PaletteToken.Ink, 38, TextAlignmentOptions.Top, "On the pendulum glass…", "fact / hotspot text");
            UiFactory.Anchor(text.rectTransform, 0.07f, 0.17f, 0.93f, 0.4f);
            text.enableAutoSizing = true;
            text.fontSizeMin = 22;
            text.fontSizeMax = 38;
            var buttons = UiFactory.Anchor(UiFactory.Rect("Buttons", card), 0.07f, 0.03f, 0.93f, 0.15f);
            UiFactory.Row(buttons, 20);
            var add = DynButton(ui, buttons, "Add", PaletteToken.Gaslight, out var addLabel);
            var close = ui.Button("Close", buttons, "ui.common.close", 110, TextRole.Body, 34, PaletteToken.Mist);

            // Clue list
            var (listPanel, listCard) = ui.Modal("ClueList", panel, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), new Vector2(0.25f, 0.05f), new Vector2(0.75f, 0.95f));
            var listTitle = ui.Label("Title", listCard, "ui.scene.listTitle", TextRole.Title, PaletteToken.Ink, 52);
            UiFactory.TopStrip(listTitle.rectTransform, 110, 10);
            var (listScroll, listContent) = ui.Scroll("List", listCard, true, 12, 16);
            UiFactory.Between((RectTransform)listScroll.transform, 130, 140);
            var item = DynButton(ui, listContent, "ListItemTemplate", PaletteToken.Parchment, out _, 120, 32);
            item.gameObject.SetActive(false);
            var listClose = ui.Button("Close", listCard, "ui.common.close", 110, TextRole.Body, 34, PaletteToken.Mist);
            var lcrt = UiFactory.BottomStrip((RectTransform)listClose.transform, 110, 16);
            lcrt.anchorMin = new Vector2(0.3f, 0);
            lcrt.anchorMax = new Vector2(0.7f, 0);

            UiFactory.SetRef(tab, "scroll", scroll);
            UiFactory.SetRef(tab, "viewport", viewport);
            UiFactory.SetRef(tab, "sceneRoot", sceneRoot);
            UiFactory.SetRef(tab, "sceneImage", sceneImage);
            UiFactory.SetRef(tab, "hotspotTemplate", hs.GetComponent<Button>());
            UiFactory.SetRef(tab, "sceneButtons", sceneButtons);
            UiFactory.SetRef(tab, "sceneButtonTemplate", sceneButton);
            UiFactory.SetRef(tab, "clues", clues);
            UiFactory.SetRef(tab, "listButton", list);
            UiFactory.SetRef(tab, "sparkle", sparkle.rectTransform);
            UiFactory.SetRef(tab, "closeUp", closeUp);
            UiFactory.SetRef(tab, "closeIcon", icon);
            UiFactory.SetRef(tab, "closeText", text);
            UiFactory.SetRef(tab, "addButton", add);
            UiFactory.SetRef(tab, "addLabel", addLabel);
            UiFactory.SetRef(tab, "closeButton", close);
            UiFactory.SetRef(tab, "listPanel", listPanel);
            UiFactory.SetRef(tab, "listContent", listContent);
            UiFactory.SetRef(tab, "listItemTemplate", item);
            UiFactory.SetRef(tab, "listClose", listClose);
            return tab;
        }

        private static SuspectsTab BuildSuspectsTab(UiFactory ui, RectTransform panel)
        {
            var tab = panel.gameObject.AddComponent<SuspectsTab>();
            Paper(ui, panel);
            var (scroll, content) = ui.Scroll("List", panel, true, 20, 24);
            UiFactory.Adaptive(scroll, Vector2.zero, Vector2.one, new Vector2(0.15f, 0), new Vector2(0.85f, 1));
            var item = ui.Image("SuspectTemplate", content, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Mist);
            item.type = Image.Type.Tiled;
            item.raycastTarget = true;
            var outline = item.gameObject.AddComponent<Outline>();
            outline.effectColor = ui.Theme.brass;
            outline.effectDistance = new Vector2(3, -3);
            var b = item.gameObject.AddComponent<Button>();
            UiFactory.Size(b, 300);
            var portrait = ui.Image("Portrait", item.transform);
            portrait.preserveAspect = true;
            UiFactory.Anchor(portrait.rectTransform, 0.01f, 0.03f, 0.3f, 0.97f);
            UiFactory.Anchor(ui.Text("Name", item.transform, TextRole.Title, PaletteToken.Ink, 50, TextAlignmentOptions.TopLeft, "Charlotte Harrow", "suspect name").rectTransform, 0.32f, 0.62f, 0.98f, 0.95f);
            var role = ui.Text("Role", item.transform, TextRole.BodyItalic, PaletteToken.Ink, 32, TextAlignmentOptions.TopLeft, "niece and apprentice", "suspect role");
            UiFactory.Anchor(role.rectTransform, 0.32f, 0.36f, 0.98f, 0.62f);
            role.enableAutoSizing = true;
            role.fontSizeMin = 20;
            role.fontSizeMax = 32;
            UiFactory.Anchor(ui.Text("Stats", item.transform, TextRole.Card, PaletteToken.Fog, 28, TextAlignmentOptions.BottomLeft, "Patience 8/8 · Pressure 0/3", "patience/pressure").rectTransform, 0.32f, 0.06f, 0.98f, 0.34f);
            UiFactory.Anchor(ui.Text("Tag", item.transform, TextRole.Card, PaletteToken.Oxblood, 28, TextAlignmentOptions.TopRight, "", "status tag").rectTransform, 0.6f, 0.75f, 0.98f, 0.97f);
            item.gameObject.SetActive(false);
            UiFactory.SetRef(tab, "list", content);
            UiFactory.SetRef(tab, "template", b);
            return tab;
        }

        private static CasebookTab BuildCasebookTab(UiFactory ui, RectTransform panel)
        {
            var tab = panel.gameObject.AddComponent<CasebookTab>();
            Paper(ui, panel);
            var search = ui.Input("Search", panel, "ui.casebook.search", 36);
            var srt = UiFactory.TopStrip((RectTransform)search.transform, 100, 16);
            srt.offsetMin = new Vector2(24, srt.offsetMin.y);
            srt.offsetMax = new Vector2(-24, srt.offsetMax.y);
            var (scroll, content) = ui.Scroll("Cards", panel, true, 12, 20);
            UiFactory.Between((RectTransform)scroll.transform, 130, 0);
            var section = ui.Text("SectionTemplate", content, TextRole.Title, PaletteToken.Oxblood, 44, TextAlignmentOptions.BottomLeft, "Evidence", "type header");
            UiFactory.Size(section, 80);
            section.gameObject.SetActive(false);
            var card = CardRow(ui, content);
            card.gameObject.SetActive(false);
            var line = DynButton(ui, content, "LineTemplate", PaletteToken.Parchment, out var lineText, 130, 30);
            lineText.textWrappingMode = TextWrappingModes.Normal;
            lineText.alignment = TextAlignmentOptions.MidlineLeft;
            line.gameObject.SetActive(false);
            var empty = ui.Label("Empty", panel, "ui.casebook.empty", TextRole.BodyItalic, PaletteToken.Ink, 36);
            UiFactory.Anchor(empty.rectTransform, 0.1f, 0.4f, 0.9f, 0.6f);
            UiFactory.SetRef(tab, "search", search);
            UiFactory.SetRef(tab, "content", content);
            UiFactory.SetRef(tab, "sectionTemplate", section);
            UiFactory.SetRef(tab, "cardTemplate", card);
            UiFactory.SetRef(tab, "empty", empty);
            UiFactory.SetRef(tab, "lineTemplate", line);
            return tab;
        }

        private static BoardTab BuildBoardTab(UiFactory ui, RectTransform panel)
        {
            var tab = panel.gameObject.AddComponent<BoardTab>();
            Paper(ui, panel, "ui_corkboard_tile", PaletteToken.Parchment);
            var help = ui.Text("Help", panel, TextRole.BodyItalic, PaletteToken.Parchment, 34, TextAlignmentOptions.Center, "Tap two cards that quarrel.", "board help");
            UiFactory.TopStrip(help.rectTransform, 80, 10);
            var (scroll, content) = ui.Scroll("Pins", panel, true, 0, 0);
            UiFactory.Between((RectTransform)scroll.transform, 100, 0);
            Object.DestroyImmediate(content.GetComponent<VerticalLayoutGroup>());
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(300, 380);
            grid.spacing = new Vector2(24, 30);
            grid.padding = new RectOffset(24, 24, 40, 40);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.Flexible;
            var tile = CardTile(ui, content);
            tile.gameObject.SetActive(false);
            var line = ui.Image("String", panel, null, PaletteToken.Oxblood);
            line.raycastTarget = false;
            UiFactory.SetRef(tab, "pins", content);
            UiFactory.SetRef(tab, "template", tile);
            UiFactory.SetRef(tab, "stringLine", line.rectTransform);
            UiFactory.SetRef(tab, "help", help);
            return tab;
        }

        // ---------------- Suspect ----------------

        private static GameObject BuildSuspect(UiFactory ui)
        {
            var root = Root("SuspectScreen");
            var screen = root.gameObject.AddComponent<SuspectScreen>();
            Paper(ui, root);
            var safe = SafeRoot(root);
            var (bar, back, name) = Header(ui, safe, null);
            var tag = ui.Text("Tag", bar, TextRole.Card, PaletteToken.Oxblood, 30, TextAlignmentOptions.MidlineRight, "", "status tag");
            UiFactory.Size(tag, -1, 0, 260);

            // Portrait column
            var portraitPanel = UiFactory.Rect("PortraitPanel", safe);
            UiFactory.Adaptive(portraitPanel, new Vector2(0, 0.6f), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0.38f, 1), new Vector4(0, 0, 0, TopBar));
            // Transparent portraits sit on parchment with a soft ink vignette and a card edge (no flat colour box).
            var frame = ui.Image("Frame", portraitPanel, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment, 1f);
            frame.type = Image.Type.Tiled;
            UiFactory.Adaptive(frame, new Vector2(0.03f, 0.22f), new Vector2(0.45f, 1f), new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.98f));
            var vignette = ui.Image("Vignette", frame.transform, UiFactory.Sprite(Ui("ui_vignette_radial")), PaletteToken.Ink, 0.55f);
            UiFactory.Stretch(vignette.rectTransform);
            var portraitView = frame.gameObject.AddComponent<PortraitView>();
            var back2 = ui.Image("Back", frame.transform);
            back2.preserveAspect = true;
            UiFactory.Stretch(back2.rectTransform);
            var front = ui.Image("Front", frame.transform);
            front.preserveAspect = true;
            UiFactory.Stretch(front.rectTransform);
            portraitView.front = front;
            portraitView.back = back2;
            var edge = ui.Image("Edge", frame.transform, UiFactory.Sprite(Ui("ui_card_frame_testimony")));
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false; // frame only: the card's parchment centre would hide the portrait
            edge.pixelsPerUnitMultiplier = 2f; // thinner card edge at portrait size
            UiFactory.Stretch(edge.rectTransform);
            var cracks = new Object[3];
            for (var i = 0; i < 3; i++)
            {
                var crack = ui.Image("Crack" + i, frame.transform, null, PaletteToken.Oxblood);
                var crt = crack.rectTransform;
                crt.anchorMin = crt.anchorMax = new Vector2(1, 1);
                // Hairline cracks fanning from the top-right corner of the glass, one per Pressure point.
                crt.sizeDelta = new Vector2(6, 150 + i * 30);
                crt.pivot = new Vector2(0.5f, 1f);
                crt.anchoredPosition = new Vector2(-18 - i * 10, -14);
                crt.localRotation = Quaternion.Euler(0, 0, -20 - i * 22);
                cracks[i] = crack;
            }
            var role = ui.Text("Role", portraitPanel, TextRole.BodyItalic, PaletteToken.Ink, 34, TextAlignmentOptions.TopLeft, "niece and apprentice", "suspect role");
            UiFactory.Adaptive(role, new Vector2(0.48f, 0.62f), new Vector2(0.97f, 0.98f), new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.35f));
            role.enableAutoSizing = true;
            role.fontSizeMin = 20;
            role.fontSizeMax = 34;
            var cups = UiFactory.Rect("Cups", portraitPanel);
            UiFactory.Adaptive(cups, new Vector2(0.48f, 0.42f), new Vector2(0.97f, 0.6f), new Vector2(0.06f, 0.13f), new Vector2(0.94f, 0.23f));
            var cupsRow = UiFactory.Row(cups, 4);
            cupsRow.childForceExpandWidth = false;
            cupsRow.childControlWidth = false;
            cupsRow.childAlignment = TextAnchor.MiddleLeft;
            var cupTemplate = ui.Image("CupTemplate", cups, UiFactory.Sprite(Ui("ui_teacup_full")), PaletteToken.Oxblood);
            cupTemplate.preserveAspect = true;
            cupTemplate.rectTransform.sizeDelta = new Vector2(58, 58);
            cupTemplate.gameObject.SetActive(false);
            // Ink on mist: parchment on moss was 4.2:1, under the 4.5:1 body-text floor.
            var tea = ui.Button("Tea", portraitPanel, "ui.suspect.tea", 100, TextRole.Body, 32, PaletteToken.Mist, PaletteToken.Ink);
            UiFactory.Adaptive(tea, new Vector2(0.48f, 0.22f), new Vector2(0.97f, 0.4f), new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.12f));

            // Chat column
            var chat = UiFactory.Rect("ChatPanel", safe);
            UiFactory.Adaptive(chat, new Vector2(0, 0), new Vector2(1, 0.6f), new Vector2(0.38f, 0), new Vector2(1, 1), new Vector4(0, 0, 0, 0));
            var chatLandscape = chat.GetComponent<AdaptiveRect>();
            chatLandscape.insets = Vector4.zero;
            var logBg = ui.Image("LogBackground", chat, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            logBg.type = Image.Type.Tiled;
            UiFactory.Between(logBg.rectTransform, 0, 260);
            var (logScroll, logContent) = ui.Scroll("Log", logBg.transform, true, 10, 20);
            UiFactory.Stretch((RectTransform)logScroll.transform);
            var q = ui.Text("QuestionTemplate", logContent, TextRole.Card, PaletteToken.Fog, 32, TextAlignmentOptions.TopLeft, "Q. Where were you last night?", "transcript question");
            q.gameObject.SetActive(false);
            var a = UiFactory.Rect("AnswerTemplate", logContent);
            var aRow = UiFactory.Row(a, 10);
            aRow.childForceExpandWidth = false;
            aRow.childControlHeight = true;
            aRow.childForceExpandHeight = false;
            aRow.childAlignment = TextAnchor.UpperLeft;
            var aText = ui.Text("Text", a, TextRole.Card, PaletteToken.Ink, 34, TextAlignmentOptions.TopLeft, "A. Class at the Birkbeck till ten…", "transcript answer");
            UiFactory.Size(aText, -1, 1, 0);
            var report = ui.IconButton("Report", a, UiFactory.Sprite(Ui("ui_icon_hint")), "ui.suspect.report", 90, PaletteToken.Oxblood);
            var share = ui.IconButton("Share", a, UiFactory.Sprite(Ui("ui_icon_share")), "ui.suspect.share", 90, PaletteToken.Fog);
            a.gameObject.SetActive(false);
            var typing = ui.Text("Typing", logContent, TextRole.Card, PaletteToken.Fog, 40, TextAlignmentOptions.Left, "…", "typing indicator");

            var (chipScroll, chipContent) = ui.Scroll("Chips", chat, false, 12, 8);
            UiFactory.BottomStrip((RectTransform)chipScroll.transform, 120, 130);
            var chip = DynButton(ui, chipContent, "ChipTemplate", PaletteToken.Parchment, out _, 100, 30);
            chip.GetComponent<LayoutElement>().minWidth = 260;
            chip.GetComponentInChildren<TMP_Text>().textWrappingMode = TextWrappingModes.NoWrap;
            chip.GetComponentInChildren<TMP_Text>().enableAutoSizing = false;
            var chipFit = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            chipFit.padding = new RectOffset(24, 24, 10, 10);
            chipFit.childControlWidth = true;
            chipFit.childControlHeight = true;
            chip.gameObject.SetActive(false);

            var inputRow = UiFactory.BottomStrip(UiFactory.Rect("InputRow", chat), 120, 4);
            var ir = UiFactory.Row(inputRow, 10);
            ir.childForceExpandWidth = false;
            ir.padding = new RectOffset(10, 10, 4, 4);
            var input = ui.Input("Input", inputRow, null, 34);
            UiFactory.Size(input, 110, 1, 0);
            var mic = ui.IconButton("Mic", inputRow, UiFactory.Sprite(Ui("ui_icon_mic")), null, 110, PaletteToken.Ink, PaletteToken.Mist);
            mic.gameObject.AddComponent<PressHold>();
            var show = ui.IconButton("ShowCard", inputRow, UiFactory.Sprite(Ui("ui_icon_casebook")), "ui.suspect.show", 110, PaletteToken.Ink, PaletteToken.Mist);
            var send = ui.Button("Send", inputRow, "ui.suspect.send", 110, TextRole.Body, 34, PaletteToken.Gaslight);
            UiFactory.Size(send, 110, 0, 170);

            var picker = Picker(ui, root);
            var toast = ToastStrip(ui, safe, TopBar + 10);

            // Consent sheet (Design Bible §2.9) — shown once, before the first call to a remote actor.
            var (consent, consentCard) = ui.Modal("Consent", root, new Vector2(0.05f, 0.2f), new Vector2(0.95f, 0.8f), new Vector2(0.22f, 0.08f), new Vector2(0.78f, 0.92f));
            var cTitle = ui.Label("Title", consentCard, "ui.consent.title", TextRole.Title, PaletteToken.Ink, 54);
            UiFactory.Anchor(cTitle.rectTransform, 0.05f, 0.8f, 0.95f, 0.96f);
            cTitle.enableAutoSizing = true;
            cTitle.fontSizeMin = 30;
            cTitle.fontSizeMax = 54;
            var cBody = ui.Label("Body", consentCard, "ui.consent.body", TextRole.Body, PaletteToken.Ink, 36, TextAlignmentOptions.TopLeft);
            UiFactory.Anchor(cBody.rectTransform, 0.07f, 0.24f, 0.93f, 0.78f);
            cBody.enableAutoSizing = true;
            cBody.fontSizeMin = 20;
            cBody.fontSizeMax = 36;
            var cButtons = UiFactory.Anchor(UiFactory.Rect("Buttons", consentCard), 0.06f, 0.04f, 0.94f, 0.2f);
            UiFactory.Row(cButtons, 20);
            var decline = ui.Button("Decline", cButtons, "ui.consent.decline", 120, TextRole.Body, 32, PaletteToken.Mist);
            var agree = ui.Button("Agree", cButtons, "ui.consent.agree", 120, TextRole.Body, 34, PaletteToken.Gaslight);
            consent.SetActive(false);
            UiFactory.SetRef(screen, "consentPanel", consent);
            UiFactory.SetRef(screen, "consentAgree", agree);
            UiFactory.SetRef(screen, "consentDecline", decline);

            UiFactory.SetRef(screen, "portrait", portraitView);
            UiFactory.SetRef(screen, "suspectName", name);
            UiFactory.SetRef(screen, "role", role);
            UiFactory.SetRef(screen, "cups", cups);
            UiFactory.SetRef(screen, "cupTemplate", cupTemplate);
            UiFactory.SetRef(screen, "cupFull", UiFactory.Sprite(Ui("ui_teacup_full")));
            UiFactory.SetRef(screen, "cupEmpty", UiFactory.Sprite(Ui("ui_teacup_empty")));
            UiFactory.SetRefs(screen, "cracks", cracks);
            UiFactory.SetRef(screen, "statusTag", tag);
            UiFactory.SetRef(screen, "tea", tea);
            UiFactory.SetRef(screen, "logScroll", logScroll);
            UiFactory.SetRef(screen, "logContent", logContent);
            UiFactory.SetRef(screen, "questionTemplate", q);
            UiFactory.SetRef(screen, "answerTemplate", a);
            UiFactory.SetRef(screen, "typing", typing.gameObject);
            UiFactory.SetRef(screen, "chips", chipContent);
            UiFactory.SetRef(screen, "chipTemplate", chip);
            UiFactory.SetRef(screen, "input", input);
            UiFactory.SetRef(screen, "placeholder", input.placeholder);
            UiFactory.SetRef(screen, "mic", mic);
            UiFactory.SetRef(screen, "showCard", show);
            UiFactory.SetRef(screen, "send", send);
            UiFactory.SetRef(screen, "back", back);
            UiFactory.SetRef(screen, "picker", picker);
            UiFactory.SetRef(screen, "toast", toast);
            Watch(root);
            return root.gameObject;
        }

        // ---------------- Accusation ----------------

        private static GameObject BuildAccusation(UiFactory ui)
        {
            var root = Root("AccusationScreen");
            var screen = root.gameObject.AddComponent<AccusationScreen>();
            Paper(ui, root);
            var safe = SafeRoot(root);
            var (bar, close, _) = Header(ui, safe, "ui.accuse.title");
            var stepLabel = ui.Text("Step", bar, TextRole.Card, PaletteToken.Oxblood, 30, TextAlignmentOptions.MidlineRight, "Step 1 of 4", "step");
            UiFactory.Size(stepLabel, -1, 0, 220);

            var body = UiFactory.Rect("Body", safe);
            UiFactory.Adaptive(body, Vector2.zero, Vector2.one, new Vector2(0.2f, 0), new Vector2(0.8f, 1), new Vector4(0, 0, 0, TopBar));
            var prompt = ui.Text("Prompt", body, TextRole.Title, PaletteToken.Ink, 64, TextAlignmentOptions.Center, "Who did it?", "step prompt");
            UiFactory.TopStrip(prompt.rectTransform, 110, 10);
            var attempts = ui.Text("Attempts", body, TextRole.Card, PaletteToken.Fog, 30, TextAlignmentOptions.Center, "Attempts left: 3", "attempts");
            UiFactory.TopStrip(attempts.rectTransform, 50, 120);
            var (scroll, content) = ui.Scroll("Options", body, true, 16, 20);
            UiFactory.Between((RectTransform)scroll.transform, 180, 170);
            var option = DynButton(ui, content, "OptionTemplate", PaletteToken.Parchment, out var optLabel, 170, 40);
            optLabel.name = "Label";
            optLabel.alignment = TextAlignmentOptions.MidlineLeft;
            optLabel.textWrappingMode = TextWrappingModes.Normal;
            optLabel.rectTransform.offsetMin = new Vector2(190, 6);
            var optImage = ui.Image("Image", option.transform);
            optImage.preserveAspect = true;
            var oirt = optImage.rectTransform;
            oirt.anchorMin = new Vector2(0, 0);
            oirt.anchorMax = new Vector2(0, 1);
            oirt.pivot = new Vector2(0, 0.5f);
            oirt.offsetMin = new Vector2(10, 5);
            oirt.offsetMax = new Vector2(170, -5);
            option.gameObject.SetActive(false);
            var card = CardRow(ui, content);
            card.gameObject.SetActive(false);

            var footer = UiFactory.BottomStrip(UiFactory.Rect("Footer", body), 150, 10);
            var fr = UiFactory.Row(footer, 20);
            fr.padding = new RectOffset(20, 20, 10, 10);
            var prev = ui.Button("Previous", footer, "ui.case.back", 130, TextRole.Body, 36, PaletteToken.Mist);
            var next = ui.Button("Next", footer, "ui.common.next", 130, TextRole.Body, 36, PaletteToken.Gaslight);
            var seal = ui.Button("Seal", footer, "ui.accuse.seal", 130, TextRole.Title, 40, PaletteToken.Oxblood, PaletteToken.Parchment);
            var wax = ui.Image("Wax", seal.transform, UiFactory.Sprite(Ui("ui_wax_seal")));
            wax.preserveAspect = true;
            var waxRt = wax.rectTransform;
            waxRt.anchorMin = new Vector2(0, 0.5f);
            waxRt.anchorMax = new Vector2(0, 0.5f);
            waxRt.pivot = new Vector2(0.5f, 0.5f);
            waxRt.sizeDelta = new Vector2(140, 140);
            waxRt.anchoredPosition = new Vector2(30, 0);
            seal.transform.Find("Label").GetComponent<RectTransform>().offsetMin = new Vector2(110, 4);

            var (result, resultCard) = ui.Modal("Result", root, new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.75f), new Vector2(0.25f, 0.15f), new Vector2(0.75f, 0.85f));
            var rTitle = ui.Text("Title", resultCard, TextRole.Title, PaletteToken.Oxblood, 56, TextAlignmentOptions.Center, "Gully shakes his head.", "result title");
            UiFactory.Anchor(rTitle.rectTransform, 0.05f, 0.75f, 0.95f, 0.95f);
            var proofLine = ui.Text("Proof", resultCard, TextRole.Body, PaletteToken.Ink, 40, TextAlignmentOptions.Center, "Your proof holds.", "proof feedback");
            UiFactory.Anchor(proofLine.rectTransform, 0.05f, 0.55f, 0.95f, 0.73f);
            var reasonLine = ui.Text("Reason", resultCard, TextRole.Body, PaletteToken.Ink, 40, TextAlignmentOptions.Center, "Your reasoning does not hold.", "reasoning feedback");
            UiFactory.Anchor(reasonLine.rectTransform, 0.05f, 0.37f, 0.95f, 0.55f);
            var attemptsLine = ui.Text("Attempts", resultCard, TextRole.Card, PaletteToken.Fog, 34, TextAlignmentOptions.Center, "Attempts left: 2", "attempts");
            UiFactory.Anchor(attemptsLine.rectTransform, 0.05f, 0.24f, 0.95f, 0.36f);
            var keep = ui.Button("Keep", resultCard, "ui.accuse.keep", 120, TextRole.Body, 38, PaletteToken.Gaslight);
            UiFactory.Anchor((RectTransform)keep.transform, 0.2f, 0.04f, 0.8f, 0.2f);

            UiFactory.SetRef(screen, "step", stepLabel);
            UiFactory.SetRef(screen, "prompt", prompt);
            UiFactory.SetRef(screen, "attempts", attempts);
            UiFactory.SetRef(screen, "options", content);
            UiFactory.SetRef(screen, "optionTemplate", option);
            UiFactory.SetRef(screen, "cardTemplate", card);
            UiFactory.SetRef(screen, "previous", prev);
            UiFactory.SetRef(screen, "next", next);
            UiFactory.SetRef(screen, "seal", seal);
            UiFactory.SetRef(screen, "close", close);
            UiFactory.SetRef(screen, "resultPanel", result);
            UiFactory.SetRef(screen, "resultTitle", rTitle);
            UiFactory.SetRef(screen, "proofLine", proofLine);
            UiFactory.SetRef(screen, "reasonLine", reasonLine);
            UiFactory.SetRef(screen, "attemptsLine", attemptsLine);
            UiFactory.SetRef(screen, "keep", keep);
            result.SetActive(false);
            Watch(root);
            return root.gameObject;
        }

        // ---------------- Verdict ----------------

        private static GameObject BuildVerdict(UiFactory ui)
        {
            var root = Root("VerdictScreen");
            var screen = root.gameObject.AddComponent<VerdictScreen>();
            Paper(ui, root);
            var safe = SafeRoot(root);
            var (scroll, content) = ui.Scroll("Page", safe, true, 24, 40);
            UiFactory.Adaptive(scroll, Vector2.zero, Vector2.one, new Vector2(0.18f, 0), new Vector2(0.82f, 1));
            var headline = ui.Text("Headline", content, TextRole.Title, PaletteToken.Oxblood, 84, TextAlignmentOptions.Center, "Case closed", "verdict headline");
            UiFactory.Size(headline, 120);
            var stamp = ui.Image("Culprit", content);
            stamp.preserveAspect = true;
            UiFactory.Size(stamp, 620);
            var gull = ui.Text("Gully", content, TextRole.Body, PaletteToken.Fog, 38, TextAlignmentOptions.Center, "Gully: “Come along quietly, now.”", "gully line");
            var confession = ui.Text("Confession", content, TextRole.BodyItalic, PaletteToken.Ink, 42, TextAlignmentOptions.Center, "“Thirty years…”", "confession");
            UiFactory.Size(ui.Label("HowTitle", content, "ui.verdict.how", TextRole.Title, PaletteToken.Oxblood, 56), 90);
            var story = UiFactory.Rect("Story", content);
            UiFactory.Column(story, 14);
            var step = UiFactory.Rect("StepTemplate", story);
            var sr = UiFactory.Row(step, 12);
            sr.childForceExpandWidth = false;
            sr.childAlignment = TextAnchor.MiddleLeft;
            var stepText = ui.Text("Text", step, TextRole.Card, PaletteToken.Ink, 32, TextAlignmentOptions.MidlineLeft, "1. Crane left the Crown & Anchor…", "reveal step");
            UiFactory.Size(stepText, -1, 1, 0);
            for (var i = 0; i < 2; i++)
            {
                var thumb = ui.Image("Card" + i, step);
                thumb.preserveAspect = true;
                UiFactory.Size(thumb, 120, 0, 120);
            }
            UiFactory.Size(step, 150);
            step.gameObject.SetActive(false);
            UiFactory.Size(ui.Label("WriteupTitle", content, "ui.verdict.writeup", TextRole.Title, PaletteToken.Oxblood, 52), 90);
            var writeup = ui.Text("Writeup", content, TextRole.Body, PaletteToken.Ink, 36, TextAlignmentOptions.TopLeft, "It was the clocks that lied first…", "write-up");
            var scoreRow = UiFactory.Rect("ScoreRow", content);
            UiFactory.Size(scoreRow, 220);
            var scr = UiFactory.Row(scoreRow, 20);
            scr.childForceExpandWidth = false;
            scr.childAlignment = TextAnchor.MiddleCenter;
            var badge = ui.Image("Badge", scoreRow);
            badge.preserveAspect = true;
            UiFactory.Size(badge, 200, 0, 200);
            var scoreCol = UiFactory.Rect("ScoreText", scoreRow);
            UiFactory.Column(scoreCol, 4);
            UiFactory.Size(scoreCol, 200, 0, 520);
            var rankName = ui.Text("Rank", scoreCol, TextRole.Title, PaletteToken.Ink, 58, TextAlignmentOptions.Left, "Inspector", "rank");
            var score = ui.Text("Score", scoreCol, TextRole.Card, PaletteToken.Oxblood, 44, TextAlignmentOptions.Left, "Score 86", "score");
            var breakdown = UiFactory.Rect("Breakdown", content);
            UiFactory.Column(breakdown, 4);
            var bRow = UiFactory.Rect("RowTemplate", breakdown);
            UiFactory.Row(bRow, 10);
            UiFactory.Size(bRow, 56);
            ui.Text("Label", bRow, TextRole.Card, PaletteToken.Ink, 30, TextAlignmentOptions.Left, "Culprit", "breakdown label");
            ui.Text("Value", bRow, TextRole.Card, PaletteToken.Ink, 30, TextAlignmentOptions.Right, "+50", "breakdown value");
            bRow.gameObject.SetActive(false);
            var buttons = UiFactory.Rect("Buttons", content);
            UiFactory.Column(buttons, 16);
            var unlocked = ui.Text("Unlocked", content, TextRole.Card, PaletteToken.Moss, 34, TextAlignmentOptions.Center, "Achievement: First case", "achievements unlocked");
            UiFactory.Size(unlocked, 80);
            unlocked.transform.SetSiblingIndex(buttons.GetSiblingIndex());
            var shareB = ui.Button("Share", buttons, "ui.verdict.share", 120, TextRole.Body, 38, PaletteToken.Gaslight);
            var shareImg = ui.Button("ShareImage", buttons, "ui.verdict.shareImage", 120, TextRole.Body, 36, PaletteToken.Mist);
            var reopen = ui.Button("Reopen", buttons, "ui.verdict.reopen", 120, TextRole.Body, 36, PaletteToken.Mist);
            var done = ui.Button("Done", buttons, "ui.verdict.done", 120, TextRole.Body, 36, PaletteToken.Parchment);

            UiFactory.SetRef(screen, "headline", headline);
            UiFactory.SetRef(screen, "culprit", stamp);
            UiFactory.SetRef(screen, "gullLine", gull);
            UiFactory.SetRef(screen, "confession", confession);
            UiFactory.SetRef(screen, "story", story);
            UiFactory.SetRef(screen, "storyStepTemplate", step);
            UiFactory.SetRef(screen, "writeup", writeup);
            UiFactory.SetRef(screen, "score", score);
            UiFactory.SetRef(screen, "breakdown", breakdown);
            UiFactory.SetRef(screen, "breakdownRowTemplate", bRow);
            UiFactory.SetRef(screen, "rankBadge", badge);
            UiFactory.SetRef(screen, "rankName", rankName);
            UiFactory.SetRef(screen, "share", shareB);
            UiFactory.SetRef(screen, "shareImage", shareImg);
            UiFactory.SetRef(screen, "unlocked", unlocked);
            UiFactory.SetRef(screen, "reopen", reopen);
            UiFactory.SetRef(screen, "done", done);
            Watch(root);
            return root.gameObject;
        }

        // ---------------- shared ----------------

        internal static RectTransform Root(string name)
        {
            var rt = UiFactory.Stretch(new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>());
            rt.gameObject.AddComponent<CanvasGroup>();
            rt.gameObject.AddComponent<RectMask2D>();
            return rt;
        }

        /// <summary>Single-tree screens: the watcher drives AdaptiveRects (no layout swap).</summary>
        internal static void Watch(RectTransform root) => root.gameObject.AddComponent<OrientationWatcher>();

        internal static T Save<T>(GameObject root) where T : Component
        {
            var path = $"{EditorPaths.ScreensRoot}/{root.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<T>();
        }

        internal static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
