using Fogbound.Core;
using Fogbound.EditorTools;
using Fogbound.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Fogbound.Tests.EditMode
{
    public class UiComponentTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        [Test]
        public void Should_InsetAnchors_When_SafeAreaHasNotch()
        {
            var (min, max) = SafeArea.Anchors(new Rect(0, 68, 780, 1594), new Vector2Int(780, 1688));
            Assert.AreEqual(0f, min.x, 1e-4);
            Assert.AreEqual(68f / 1688f, min.y, 1e-4);
            Assert.AreEqual(1f, max.x, 1e-4);
            Assert.AreEqual(1662f / 1688f, max.y, 1e-4);
        }

        [Test]
        public void Should_ClampAnchors_When_SafeAreaExceedsScreen()
        {
            var (min, max) = SafeArea.Anchors(new Rect(-10, -10, 2000, 2000), new Vector2Int(1000, 1000));
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }

        [Test]
        public void Should_ApplyAnchorsToRect_When_SafeAreaApplied()
        {
            _root = new GameObject("safe", typeof(RectTransform));
            var area = _root.AddComponent<SafeArea>();
            area.Apply(new Rect(0, 100, 1000, 1800), new Vector2Int(1000, 2000));
            var rt = (RectTransform)_root.transform;
            Assert.AreEqual(0.05f, rt.anchorMin.y, 1e-4);
            Assert.AreEqual(0.95f, rt.anchorMax.y, 1e-4);
        }

        [Test]
        public void Should_ToggleLayouts_When_AspectChanges()
        {
            _root = new GameObject("screen", typeof(RectTransform));
            var portrait = new GameObject("Portrait");
            var landscape = new GameObject("Landscape");
            portrait.transform.SetParent(_root.transform);
            landscape.transform.SetParent(_root.transform);
            var w = _root.AddComponent<OrientationWatcher>();
            w.portrait = portrait;
            w.landscape = landscape;
            var events = 0;
            w.Changed += _ => events++;

            w.Refresh(new Vector2(1920, 1080));
            Assert.IsTrue(w.IsLandscape);
            Assert.IsTrue(landscape.activeSelf);
            Assert.IsFalse(portrait.activeSelf);

            w.Refresh(new Vector2(1080, 1920));
            Assert.IsFalse(w.IsLandscape);
            Assert.IsTrue(portrait.activeSelf);
            Assert.IsFalse(landscape.activeSelf);

            w.Refresh(new Vector2(1000, 2000));
            Assert.AreEqual(2, events, "no event when orientation is unchanged");
        }

        [Test]
        public void Should_StackToastAboveBubble_When_TheyShareABand()
        {
            // Container 0..1000; bubble 100..500.
            Assert.AreEqual(0f, Toast.Shift(700, 850, 100, 500, 1000, 0), "clear above: no move");
            Assert.AreEqual(500f + Toast.Gap - 400f, Toast.Shift(400, 550, 100, 500, 1000, 0), 1e-3, "overlap: bottom sits a gap above the bubble");
            Assert.AreEqual(300f - Toast.Gap - 550f, Toast.Shift(400, 550, 300, 900, 1000, 0), 1e-3, "no room above: goes below");
        }

        [Test]
        public void Should_KeepTitleOnOneLine_When_TitleIsLong()
        {
            var theme = ProjectAssets.Theme;
            Assume.That(theme != null && theme.title != null, "theme");
            _root = new GameObject("canvas", typeof(Canvas));
            var label = new GameObject("title", typeof(RectTransform));
            label.transform.SetParent(_root.transform, false);
            ((RectTransform)label.transform).sizeDelta = new Vector2(420, 120);
            var tmp = label.AddComponent<TextMeshProUGUI>();
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.enableAutoSizing = true;
            var themed = label.AddComponent<ThemedText>();
            themed.role = TextRole.Title;
            themed.baseSize = 48;
            themed.Apply(theme, new SettingsData { Lang = "vi" });
            tmp.text = "Những Ngọn Đèn Khí Cuối Cùng Của Người Thắp Đèn";
            tmp.ForceMeshUpdate(true, true);
            Assert.AreEqual(1, tmp.textInfo.lineCount, "single line");
            Assert.GreaterOrEqual(tmp.fontSize, 48 * themed.minSizeRatio - 0.01f);
        }

        [Test]
        public void Should_SwapFontAndScale_When_SettingsChange()
        {
            var theme = ScriptableObject.CreateInstance<FogboundTheme>();
            var body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetBuilder.AssetPath("LibreBaskerville SDF"));
            var easy = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetBuilder.AssetPath("AtkinsonHyperlegible SDF"));
            Assume.That(body != null && easy != null, "font assets built (Fogbound/Fonts/Build TMP Font Assets)");
            theme.body = body;
            theme.accessible = easy;
            try
            {
                _root = new GameObject("label", typeof(RectTransform));
                var tmp = _root.AddComponent<TextMeshProUGUI>();
                var themed = _root.AddComponent<ThemedText>();
                themed.role = TextRole.Body;
                themed.color = PaletteToken.Oxblood;
                themed.baseSize = 40;

                themed.Apply(theme, new SettingsData { TextSize = TextSizes.Large, AccessibleFont = true });
                Assert.AreSame(easy, tmp.font);
                Assert.AreEqual(48f, tmp.fontSize, 1e-3);
                Assert.AreEqual((Color)theme.oxblood, tmp.color);

                themed.Apply(theme, new SettingsData());
                Assert.AreSame(body, tmp.font);
                Assert.AreEqual(40f, tmp.fontSize, 1e-3);
            }
            finally
            {
                Object.DestroyImmediate(theme);
            }
        }

        [Test]
        public void Should_EmitTopLeftShape_When_PlacingHotspot()
        {
            // Anchors (bottom-left origin) 0.1..0.4 × 0.2..0.5 are the JSON shape x .1, y .5, w .3, h .3 (top-left origin),
            // the exact inverse of how SceneTab anchors hotspot buttons.
            Assert.AreEqual("{\"x\": 0.1, \"y\": 0.5, \"w\": 0.3, \"h\": 0.3}", HotspotPlacementTool.ShapeJson(new Vector2(0.1f, 0.2f), new Vector2(0.4f, 0.5f)));
        }

        [Test]
        public void Should_MatchCorePalette_When_ThemeCreated()
        {
            var theme = ScriptableObject.CreateInstance<FogboundTheme>();
            try
            {
                Assert.AreEqual((Color)FogboundTheme.Hex(Palette.Gaslight), theme.Get(PaletteToken.Gaslight));
                Assert.AreEqual((Color)new Color32(0x2E, 0x3B, 0x40, 255), theme.fog);
            }
            finally
            {
                Object.DestroyImmediate(theme);
            }
        }
    }
}
