using System.IO;
using Fogbound.Core;
using Fogbound.Runtime;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Generates the M0 screen prefabs (Title, Settings) and the Boot scene from code, so layout changes are
    /// reviewable C# diffs instead of YAML. Re-run after changing this file: Fogbound/Build/Rebuild Boot + Screens.
    /// </summary>
    public static class M0ScreenBuilder
    {
        public const string TitlePath = EditorPaths.ScreensRoot + "/TitleScreen.prefab";
        public const string SettingsPath = EditorPaths.ScreensRoot + "/SettingsScreen.prefab";
        public const string ScrimPath = EditorPaths.ArtRoot + "/Generated/ui_scrim.png";

        private const float MenuButtonHeight = 132f;
        private const float ChoiceHeight = 120f;

        [MenuItem("Fogbound/Build/Rebuild Boot + Screens", priority = 60)]
        public static void BuildAll()
        {
            var theme = ProjectAssets.Theme;
            if (theme == null)
            {
                Debug.LogError("[build] run Fogbound/Setup/Create Config Assets first");
                return;
            }
            Directory.CreateDirectory(EditorPaths.ScreensRoot);
            EnsureScrim();
            var ui = new UiFactory(theme);
            var settings = Save(BuildSettings(ui), SettingsPath).GetComponent<SettingsScreen>();
            Save(BuildTitle(ui, settings), TitlePath);
            BuildBootScene();
            Debug.Log("[build] Boot scene + Title/Settings prefabs rebuilt");
        }

        private static GameObject Save(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- Title ----------

        private static GameObject BuildTitle(UiFactory ui, SettingsScreen settingsPrefab)
        {
            var root = ScreenRoot("TitleScreen");
            var screen = root.gameObject.AddComponent<TitleScreen>();
            var scrim = UiFactory.Sprite(ScrimPath);

            // Portrait: wordmark in the open sky, menu over a fog scrim at the bottom.
            var portrait = Layout("Portrait", root);
            ui.Cover("Background", portrait, UiFactory.Sprite(EditorPaths.ArtRoot + "/Brand/key_art_portrait.png"));
            AtmosphereBuilder.Glow(portrait, new Vector2(0.45f, 0.42f), new Vector2(1.05f, 0.80f), 0.32f);
            AtmosphereBuilder.Fog(portrait, 0.5f, 2.6f);
            UiFactory.Anchor(ui.Image("Scrim", portrait, scrim, PaletteToken.Fog, 0.85f).rectTransform, 0, 0, 1, 0.55f);
            var pSafe = SafeRoot(portrait);
            Wordmark(ui, pSafe, 0.06f, 0.70f, 0.94f, 0.985f);
            Menu(ui, UiFactory.Anchor(UiFactory.Rect("Menu", pSafe), 0.1f, 0.035f, 0.9f, 0.43f));

            // Landscape: the art's open left side carries wordmark + menu.
            var landscape = Layout("Landscape", root);
            ui.Cover("Background", landscape, UiFactory.Sprite(EditorPaths.ArtRoot + "/Brand/key_art_landscape.png"));
            AtmosphereBuilder.Glow(landscape, new Vector2(0.55f, 0.25f), new Vector2(0.95f, 0.95f), 0.3f);
            AtmosphereBuilder.Fog(landscape, 0.5f, 3.2f);
            var lScrim = ui.Image("Scrim", landscape, scrim, PaletteToken.Fog, 0.8f).rectTransform;
            UiFactory.Anchor(lScrim, 0, 0, 0.5f, 1);
            lScrim.localRotation = Quaternion.identity;
            var lSafe = SafeRoot(landscape);
            Wordmark(ui, lSafe, 0.05f, 0.70f, 0.38f, 0.985f);
            Menu(ui, UiFactory.Anchor(UiFactory.Rect("Menu", lSafe), 0.07f, 0.03f, 0.36f, 0.68f));

            Watch(root, portrait, landscape);

            var soon = ui.Image("ComingSoon", root, null, PaletteToken.Ink, 0.85f);
            var srt = UiFactory.Anchor(soon.rectTransform, 0.2f, 0.47f, 0.8f, 0.53f);
            srt.offsetMin = Vector2.zero;
            var note = ui.Label("Label", soon.transform, "ui.common.soon", TextRole.Body, PaletteToken.Parchment, 44);
            UiFactory.Stretch(note.rectTransform);
            soon.gameObject.SetActive(false);

            var so = new SerializedObject(screen);
            so.FindProperty("settingsScreen").objectReferenceValue = settingsPrefab;
            so.FindProperty("comingSoon").objectReferenceValue = soon.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root.gameObject;
        }

        private static void Wordmark(UiFactory ui, Transform parent, float xMin, float yMin, float xMax, float yMax)
        {
            var img = ui.Image("Wordmark", parent, UiFactory.Sprite(EditorPaths.ArtRoot + "/Brand/logo_wordmark.png"));
            img.preserveAspect = true;
            UiFactory.Anchor(img.rectTransform, xMin, yMin, xMax, yMax);
        }

        private static void Menu(UiFactory ui, RectTransform menu)
        {
            // Buttons shrink from their preferred 132 down to the 44-pt minimum when the column is short (landscape phones).
            var column = UiFactory.Column(menu, 18);
            column.childAlignment = TextAnchor.LowerCenter;
            foreach (var (action, key) in new[]
                     {
                         (TitleScreen.Continue, "ui.title.continue"),
                         (TitleScreen.Cases, "ui.title.cases"),
                         (TitleScreen.Morning, "ui.title.morning"),
                         (TitleScreen.Office, "ui.title.office"),
                         (TitleScreen.Settings, "ui.title.settings"),
                     })
            {
                var primary = action == TitleScreen.Continue;
                var b = ui.Button(action, menu, key, MenuButtonHeight, TextRole.Title, 58,
                    primary ? PaletteToken.Gaslight : PaletteToken.Parchment);
                b.gameObject.AddComponent<MenuAction>().action = action;
            }
        }

        // ---------- Settings ----------

        private static GameObject BuildSettings(UiFactory ui)
        {
            var root = ScreenRoot("SettingsScreen");
            var screen = root.gameObject.AddComponent<SettingsScreen>();
            var paper = UiFactory.Sprite(EditorPaths.ArtRoot + "/UI/ui_paper_tile.png");

            // Both columns scroll: privacy controls made the list taller than a 360×640 phone.
            var portrait = Layout("Portrait", root);
            Paper(ui, portrait, paper);
            var (pScroll, pContent) = ui.Scroll("Column", SafeRoot(portrait), true, 12, 0);
            UiFactory.Anchor((RectTransform)pScroll.transform, 0.05f, 0.02f, 0.95f, 0.98f);
            SettingsColumn(ui, pContent, stacked: true);

            var landscape = Layout("Landscape", root);
            Paper(ui, landscape, paper);
            var (lScroll, lContent) = ui.Scroll("Column", SafeRoot(landscape), true, 10, 0);
            UiFactory.Anchor((RectTransform)lScroll.transform, 0.18f, 0.03f, 0.82f, 0.97f);
            SettingsColumn(ui, lContent, stacked: false);

            Watch(root, portrait, landscape);

            var (confirm, card) = ui.Modal("DeleteConfirm", root, new Vector2(0.06f, 0.3f), new Vector2(0.94f, 0.7f), new Vector2(0.25f, 0.2f), new Vector2(0.75f, 0.8f));
            var ask = ui.Label("Ask", card, "ui.settings.deleteAsk", TextRole.Body, PaletteToken.Ink, 38);
            UiFactory.Anchor(ask.rectTransform, 0.06f, 0.35f, 0.94f, 0.94f);
            ask.enableAutoSizing = true;
            ask.fontSizeMin = 22;
            ask.fontSizeMax = 38;
            var buttons = UiFactory.Anchor(UiFactory.Rect("Buttons", card), 0.06f, 0.06f, 0.94f, 0.3f);
            UiFactory.Row(buttons, 20);
            var cancel = ui.Button("Cancel", buttons, "ui.settings.deleteCancel", 120, TextRole.Body, 32, PaletteToken.Mist);
            var ok = ui.Button("Confirm", buttons, "ui.settings.deleteConfirm", 120, TextRole.Body, 32, PaletteToken.Oxblood);
            confirm.SetActive(false);
            var so = new SerializedObject(screen);
            so.FindProperty("deletePanel").objectReferenceValue = confirm;
            so.FindProperty("deleteConfirm").objectReferenceValue = ok;
            so.FindProperty("deleteCancel").objectReferenceValue = cancel;
            so.ApplyModifiedPropertiesWithoutUndo();
            return root.gameObject;
        }

        private static void Paper(UiFactory ui, Transform parent, Sprite paper)
        {
            var bg = ui.Image("Background", parent, paper, PaletteToken.Parchment);
            bg.type = UnityEngine.UI.Image.Type.Tiled;
            bg.pixelsPerUnitMultiplier = 0.5f;
            UiFactory.Stretch(bg.rectTransform);
        }

        private static void SettingsColumn(UiFactory ui, RectTransform column, bool stacked)
        {
            // Unity's fake-null makes `??` unsafe on GetComponent; TryGetComponent is exact.
            var v = column.TryGetComponent<VerticalLayoutGroup>(out var existing) ? existing : UiFactory.Column(column, stacked ? 12 : 10);
            v.childAlignment = TextAnchor.UpperCenter;

            var header = UiFactory.Rect("Header", column);
            UiFactory.Size(header, 140);
            var headerRow = UiFactory.Row(header, 24);
            headerRow.childForceExpandWidth = false;
            headerRow.childForceExpandHeight = false;
            var back = ui.Button("Back", header, "ui.common.back", 120, TextRole.Body, 40);
            back.gameObject.AddComponent<MenuAction>().action = SettingsScreen.BackAction;
            UiFactory.Size(back, 120, 0, 240);
            var title = ui.Label("Title", header, "ui.settings.title", TextRole.Title, PaletteToken.Ink, 84, TextAlignmentOptions.Left);
            UiFactory.Size(title, -1, 1);

            Group(ui, column, stacked, SettingsRules.TextSize, "ui.settings.textSize",
                (TextSizes.Small, "ui.settings.textSize.S"), (TextSizes.Medium, "ui.settings.textSize.M"), (TextSizes.Large, "ui.settings.textSize.L"));
            Group(ui, column, stacked, SettingsRules.ReduceMotion, "ui.settings.reduceMotion", OnOff());
            Group(ui, column, stacked, SettingsRules.Hunches, "ui.settings.hunches", OnOff());
            Group(ui, column, stacked, SettingsRules.AccessibleFont, "ui.settings.accessibleFont", OnOff());
            Group(ui, column, stacked, SettingsRules.AiReplies, "ui.settings.aiReplies", OnOff());
            var budget = ui.Text("Budget", column, TextRole.Card, PaletteToken.Moss, 30, TextAlignmentOptions.Left, "Interrogation budget: 200 questions left this session", "interrogation budget");
            UiFactory.Size(budget, 56);
            var privacy = ui.Label("Privacy", column, "ui.settings.privacy", TextRole.Body, PaletteToken.Ink, 30, TextAlignmentOptions.Left);
            UiFactory.Size(privacy, stacked ? 160 : 90);
            Group(ui, column, stacked, SettingsRules.Analytics, "ui.settings.analytics", OnOff());
            Group(ui, column, stacked, SettingsRules.Lang, "ui.settings.language", ("en", "ui.settings.lang.en"), ("vi", "ui.settings.lang.vi"));
            var delete = ui.Button("DeleteData", column, "ui.settings.deleteData", ChoiceHeight, TextRole.Body, 34, PaletteToken.Mist);
            delete.gameObject.AddComponent<MenuAction>().action = SettingsScreen.DeleteAction;
            UiFactory.Size(delete, ChoiceHeight);
        }

        private static (string, string)[] OnOff() => new[] { (SettingsRules.On, "ui.common.on"), (SettingsRules.Off, "ui.common.off") };

        private static void Group(UiFactory ui, RectTransform column, bool stacked, string group, string labelKey, params (string value, string key)[] choices)
        {
            var block = UiFactory.Rect(group, column);
            RectTransform choicesRow;
            if (stacked)
            {
                UiFactory.Column(block, 8).childAlignment = TextAnchor.UpperLeft;
                var label = ui.Label("Label", block, labelKey, TextRole.Body, PaletteToken.Ink, 44, TextAlignmentOptions.Left);
                UiFactory.Size(label, 64);
                choicesRow = UiFactory.Rect("Choices", block);
                UiFactory.Size(choicesRow, ChoiceHeight);
            }
            else
            {
                UiFactory.Row(block, 24);
                UiFactory.Size(block, ChoiceHeight);
                var label = ui.Label("Label", block, labelKey, TextRole.Body, PaletteToken.Ink, 44, TextAlignmentOptions.Left);
                UiFactory.Size(label, -1, 0.8f, 0);
                choicesRow = UiFactory.Rect("Choices", block);
                UiFactory.Size(choicesRow, -1, 1.2f, 0);
            }
            UiFactory.Row(choicesRow, 14);
            foreach (var (value, key) in choices)
            {
                var b = ui.Button(value, choicesRow, key, ChoiceHeight, TextRole.Body, 40, PaletteToken.Mist, PaletteToken.Ink, 1f);
                UiFactory.Size(b, -1, 1, 0);
                var choice = b.gameObject.AddComponent<SettingChoice>();
                choice.group = group;
                choice.value = value;
                choice.background = b.GetComponent<ThemedImage>();
            }
        }

        // ---------- shared ----------

        private static RectTransform ScreenRoot(string name)
        {
            var rt = UiFactory.Stretch(new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>());
            rt.gameObject.AddComponent<CanvasGroup>();
            return rt;
        }

        private static RectTransform Layout(string name, Transform root)
        {
            var rt = UiFactory.Stretch(UiFactory.Rect(name, root));
            rt.gameObject.AddComponent<RectMask2D>();
            return rt;
        }

        // DECISION: each layout owns a full-bleed background plus its own SafeRoot, so key art fills the notch area
        // while widgets stay inside Screen.safeArea.
        private static RectTransform SafeRoot(Transform parent)
        {
            var rt = UiFactory.Stretch(UiFactory.Rect("SafeRoot", parent));
            rt.gameObject.AddComponent<SafeArea>();
            return rt;
        }

        private static void Watch(RectTransform root, RectTransform portrait, RectTransform landscape)
        {
            var w = root.gameObject.AddComponent<OrientationWatcher>();
            w.portrait = portrait.gameObject;
            w.landscape = landscape.gameObject;
            landscape.gameObject.SetActive(false);
        }

        /// <summary>A vertical alpha ramp (opaque at the bottom) used under menus for legibility.</summary>
        private static void EnsureScrim()
        {
            if (File.Exists(ScrimPath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(ScrimPath));
            var tex = new Texture2D(8, 256, TextureFormat.RGBA32, false);
            for (var y = 0; y < 256; y++)
            {
                var t = y / 255f;
                var a = Mathf.Clamp01(1f - Mathf.SmoothStep(0f, 1f, t));
                for (var x = 0; x < 8; x++) tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            File.WriteAllBytes(ScrimPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ScrimPath);
        }

        // ---------- Boot scene ----------

        private static void BuildBootScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // NewScene unloads unused assets: load references only after it, or they serialize as null.
            var theme = ProjectAssets.Theme;
            var title = AssetDatabase.LoadAssetAtPath<GameObject>(TitlePath).GetComponent<TitleScreen>();

            var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.fog;
            cam.transform.position = new Vector3(0, 0, -10);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvasGo = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var host = UiFactory.Stretch(UiFactory.Rect("ScreenHost", canvasGo.transform));
            var router = canvasGo.AddComponent<ScreenRouter>();
            var rso = new SerializedObject(router);
            rso.FindProperty("host").objectReferenceValue = host;
            rso.ApplyModifiedPropertiesWithoutUndo();

            var boot = new GameObject("Boot").AddComponent<Bootstrapper>();
            // Sfx plays 2D one-shots; the scene needs exactly one listener.
            boot.gameObject.AddComponent<AudioListener>();
            var bso = new SerializedObject(boot);
            bso.FindProperty("locator").objectReferenceValue = ProjectAssets.Locator;
            bso.FindProperty("theme").objectReferenceValue = theme;
            bso.FindProperty("art").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ArtCatalog>(M1ScreenBuilder.ArtCatalogPath);
            bso.FindProperty("screens").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScreenCatalog>(M1ScreenBuilder.ScreenCatalogPath);
            bso.FindProperty("sfx").objectReferenceValue = AtmosphereBuilder.BuildSfxCatalog();
            bso.FindProperty("router").objectReferenceValue = router;
            bso.FindProperty("firstScreen").objectReferenceValue = title;
            bso.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(EditorPaths.BootScene));
            EditorSceneManager.SaveScene(scene, EditorPaths.BootScene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(EditorPaths.BootScene, true) };
        }
    }
}
