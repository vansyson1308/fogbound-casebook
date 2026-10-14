using System.Linq;
using Fogbound.EditorTools;
using Fogbound.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Fogbound.Tests.EditMode
{
    /// <summary>Guards the CLAUDE.md rules that live in assets: screen structure, no UI literals, import rules, validator.</summary>
    public class ProjectStructureTests
    {
        private static string[] ScreenPrefabs() =>
            AssetDatabase.FindAssets("t:Prefab", new[] { EditorPaths.ScreensRoot }).Select(AssetDatabase.GUIDToAssetPath).ToArray();

        [Test]
        public void Should_HandleBothOrientationsAndSafeArea_When_ScreenPrefabExists()
        {
            var paths = ScreenPrefabs();
            Assert.IsNotEmpty(paths, "no screen prefabs");
            foreach (var path in paths)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(go.GetComponent<ScreenBase>(), path + ": ScreenBase");
                var w = go.GetComponent<OrientationWatcher>();
                Assert.IsNotNull(w, path + ": OrientationWatcher");
                if (w.portrait != null || w.landscape != null)
                {
                    // Two-layout screens: both layouts, each with its SafeRoot.
                    Assert.IsNotNull(w.portrait, path + ": Portrait layout");
                    Assert.IsNotNull(w.landscape, path + ": Landscape layout");
                    Assert.IsNotNull(w.portrait.GetComponentInChildren<SafeArea>(true), path + ": portrait SafeRoot");
                    Assert.IsNotNull(w.landscape.GetComponentInChildren<SafeArea>(true), path + ": landscape SafeRoot");
                }
                else
                {
                    // Single-tree screens: orientation-specific anchors on the main regions.
                    Assert.IsNotEmpty(go.GetComponentsInChildren<AdaptiveRect>(true), path + ": AdaptiveRect regions");
                    Assert.IsNotNull(go.GetComponentInChildren<SafeArea>(true), path + ": SafeRoot");
                }
            }
        }

        [Test]
        public void Should_ListEveryScreen_When_CatalogBuilt()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ScreenCatalog>(M1ScreenBuilder.ScreenCatalogPath);
            Assert.IsNotNull(catalog);
            foreach (var screen in new Object[] { catalog.title, catalog.settings, catalog.caseSelect, catalog.briefing, catalog.caseScreen, catalog.suspect, catalog.accusation, catalog.verdict })
                Assert.IsNotNull(screen);
            var art = AssetDatabase.LoadAssetAtPath<ArtCatalog>(M1ScreenBuilder.ArtCatalogPath);
            Assert.IsNotNull(art.Get("scene_c01_shop"));
            Assert.IsNotNull(art.Portrait("char_c01_lottie", "nervous"));
            Assert.IsNotNull(art.Icon("ev_c01_cup"));
        }

        [Test]
        public void Should_LocalizeEveryLabel_When_ScreenHasText()
        {
            foreach (var path in ScreenPrefabs())
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var tmp in go.GetComponentsInChildren<TMP_Text>(true))
                {
                    var loc = tmp.GetComponent<LocalizedText>();
                    if (loc == null)
                    {
                        // Presenter-filled labels must say so (DynamicText); anything else would be a literal.
                        Assert.IsNotNull(tmp.GetComponent<DynamicText>(), $"{path}: '{tmp.name}' has text but neither LocalizedText nor DynamicText");
                        continue;
                    }
                    Assert.IsNotEmpty(loc.key, $"{path}: '{tmp.name}' LocalizedText has no key");
                }
            }
        }

        [Test]
        public void Should_WireEveryBootReference_When_BootSceneOpens()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(EditorPaths.BootScene, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var boot = scene.GetRootGameObjects().Select(g => g.GetComponent<Bootstrapper>()).FirstOrDefault(b => b != null);
                Assert.IsNotNull(boot, "Bootstrapper");
                var so = new SerializedObject(boot);
                foreach (var field in new[] { "locator", "theme", "router", "firstScreen" })
                    Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, "Bootstrapper." + field);
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Should_KeepPrefilledGlyphs_When_FontAssetsBuilt()
        {
            var theme = ProjectAssets.Theme;
            Assert.IsNotNull(theme, "FogboundTheme.asset");
            foreach (var font in new[] { theme.title, theme.body, theme.bodyItalic, theme.card, theme.accessible, theme.accessibleBold })
            {
                Assert.IsNotNull(font, "theme font assigned");
                Assert.IsFalse(new SerializedObject(font).FindProperty("m_ClearDynamicDataOnBuild").boolValue, font.name + " clears on build");
                Assert.IsTrue(font.HasCharacters("Detective 9:40 — “Q.”"), font.name + " Latin pre-filled");
                Assert.AreEqual(1, font.fallbackFontAssetTable.Count, font.name + " has exactly one VI fallback");
                Assert.IsTrue(font.fallbackFontAssetTable[0].HasCharacters("Tiếng Việt — Thám tử Hattie đã tìm thấy manh mối"), font.name + " VI fallback covers VI text");
            }
            foreach (var font in new[] { theme.viTitle, theme.viBody, theme.viBodyItalic, theme.viCard, theme.viAccessible, theme.viAccessibleBold })
            {
                Assert.IsNotNull(font, "theme VI font assigned");
                Assert.IsTrue(font.HasCharacters("Tiếng Việt — Thám tử Hattie đã tìm thấy manh mối"), font.name + " VI pre-filled");
            }
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetBuilder.AssetPath(FontAssetBuilder.LegacyFallbackAsset)), "LiberationSans fallback retired");
        }

        [Test]
        public void Should_HaveOnlyBootInBuild_When_BeforeM3()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(new[] { EditorPaths.BootScene }, scenes);
        }

        [TestCase("Assets/_Fogbound/Art/Scenes/scene_c01_shop.png")]
        [TestCase("Assets/_Fogbound/Art/Chars/char_c01_lottie_neutral.png")]
        public void Should_ImportCompressed_When_AndroidIsActive(string path)
        {
            // Guards the silent fallback seen in M4: an override that Unity can't honour leaves the texture RGBA32.
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android) Assert.Ignore("Android not active");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Assert.AreNotEqual(TextureFormat.RGBA32, tex.format, path + " imported uncompressed");
        }

        [TestCase("Assets/_Fogbound/Art/Scenes/scene_c01_shop.png", TextureImporterFormat.ASTC_6x6, false)]
        [TestCase("Assets/_Fogbound/Art/Chars/char_c01_lottie_neutral.png", TextureImporterFormat.ASTC_6x6, false)]
        [TestCase("Assets/_Fogbound/Art/Evidence/ev_c01_cup.png", TextureImporterFormat.ASTC_4x4, false)]
        [TestCase("Assets/_Fogbound/Art/Brand/logo_wordmark.png", TextureImporterFormat.ASTC_4x4, false)]
        public void Should_ApplyImportRules_When_ArtImported(string path, TextureImporterFormat format, bool mips)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.IsNotNull(ti, path);
            Assert.AreEqual(TextureImporterType.Sprite, ti.textureType);
            Assert.AreEqual(SpriteImportMode.Single, ti.spriteImportMode);
            Assert.IsTrue(ti.sRGBTexture);
            Assert.AreEqual(mips, ti.mipmapEnabled);
            Assert.LessOrEqual(ti.maxTextureSize, ArtImportRules.MaxSize);
            var android = ti.GetPlatformTextureSettings("Android");
            Assert.IsTrue(android.overridden);
            Assert.AreEqual(format, android.format);
        }

        [TestCase("Assets/_Fogbound/Art/Evidence/ev_c01_cup_256.png", "Evidence")]
        [TestCase("Assets/_Fogbound/Art/UI/ui_wax_seal.png", "UI")]
        public void Should_ImportUncompressedForAtlas_When_TextureIsAtlased(string path, string atlas)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression);
            Assert.IsFalse(ti.GetPlatformTextureSettings("Android").overridden);
            var atlasImporter = (UnityEditor.U2D.SpriteAtlasImporter)AssetImporter.GetAtPath($"{SpriteAtlasBuilder.AtlasDir}/{atlas}.spriteatlasv2");
            Assert.IsNotNull(atlasImporter, atlas);
            Assert.AreEqual(TextureImporterFormat.ASTC_4x4, atlasImporter.GetPlatformSettings("Android").format);
        }

        [Test]
        public void Should_BeGreen_When_ValidatingContentThroughCore()
        {
            var run = ContentMenu.ValidateAll();
            Assert.Greater(run.Files, 0);
            Assert.AreEqual(0, run.Fails, string.Join("\n", run.Lines));
        }
    }
}
