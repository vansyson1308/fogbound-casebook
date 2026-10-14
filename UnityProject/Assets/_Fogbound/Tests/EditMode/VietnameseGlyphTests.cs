using System.Collections.Generic;
using Fogbound.Core;
using Fogbound.EditorTools;
using Fogbound.Runtime;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Fogbound.Tests.EditMode
{
    /// <summary>M6: every font asset (directly or through its VI fallback) renders Vietnamese without tofu.</summary>
    public class VietnameseGlyphTests
    {
        private const string Sample = "ấ ờ ữ Đ ệ — Thám tử Hattie, Ông Phường, Bà Ưng";

        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        public static IEnumerable<string> AllFonts() => FontAssetBuilder.AllAssetNames;

        [TestCaseSource(nameof(AllFonts))]
        public void Should_HaveNoMissingGlyphs_When_RenderingVietnamese(string assetName)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetBuilder.AssetPath(assetName));
            Assert.IsNotNull(font, assetName + " built (Fogbound/Fonts/Build TMP Font Assets)");

            Assert.IsTrue(font.HasCharacters(Sample, out uint[] missing, true, false),
                assetName + " missing: " + (missing == null ? "" : string.Join(" ", System.Array.ConvertAll(missing, u => "U+" + u.ToString("X4")))));

            _root = new GameObject("canvas", typeof(Canvas));
            var label = new GameObject("vi", typeof(RectTransform));
            label.transform.SetParent(_root.transform, false);
            ((RectTransform)label.transform).sizeDelta = new Vector2(4000, 200);
            var tmp = label.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            var info = tmp.GetTextInfo(Sample);
            Assert.AreEqual(Sample.Length, info.characterCount, assetName + " character count");
            for (var i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (char.IsWhiteSpace(ch.character)) continue;
                Assert.IsTrue(ch.textElement != null && ch.textElement.glyphIndex != 0,
                    $"{assetName}: '{ch.character}' (U+{(int)ch.character:X4}) rendered as missing glyph");
            }
        }

        [Test]
        public void Should_UseVietnameseFaces_When_LanguageIsVi()
        {
            var theme = ProjectAssets.Theme;
            Assume.That(theme != null && theme.viBody != null, "theme VI fonts assigned");
            foreach (var role in new[] { TextRole.Title, TextRole.Body, TextRole.BodyItalic, TextRole.Card })
            {
                foreach (var easy in new[] { false, true })
                {
                    var vi = theme.Font(role, easy, "vi");
                    Assert.IsTrue(vi.HasCharacters(Sample), $"{role}/easy={easy} VI primary {vi.name} covers VI");
                    Assert.AreSame(theme.Font(role, easy), theme.Font(role, easy, "en"), "EN unchanged");
                }
            }
        }

        [Test]
        public void Should_SwapToViFont_When_SettingsLanguageChanges()
        {
            var theme = ProjectAssets.Theme;
            Assume.That(theme != null && theme.viBody != null, "theme VI fonts assigned");
            _root = new GameObject("label", typeof(RectTransform));
            var tmp = _root.AddComponent<TextMeshProUGUI>();
            var themed = _root.AddComponent<ThemedText>();
            themed.role = TextRole.Body;

            themed.Apply(theme, new SettingsData { Lang = "vi" });
            Assert.AreSame(theme.viBody, tmp.font);
            themed.Apply(theme, new SettingsData { Lang = "en" });
            Assert.AreSame(theme.body, tmp.font);
        }
    }
}
