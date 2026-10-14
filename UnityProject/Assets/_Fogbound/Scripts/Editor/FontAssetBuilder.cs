using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// TMP SDF font assets for the bundled OFL fonts, pre-filled with Latin + Vietnamese.
    /// DECISION: atlases stay Dynamic (multi-atlas) so player-typed text never shows missing glyphs; the
    /// pre-filled characters are saved in the asset and "clear dynamic data on build" is off, so builds ship them
    /// (no runtime rasterisation for common text, and builds no longer rewrite the assets). 1024² at 44 pt keeps the
    /// six fonts at ~7 MB of Alpha8 texture memory.
    /// DECISION: none of the bundled OFL faces cover Vietnamese (checked with fontTools: Baskerville lacks 68/102
    /// VI letters, the others ~95). Every font falls back to LiberationSans (OFL, shipped with TMP Essentials), which
    /// covers all of them. Owner item: supply VI-capable serif faces (see docs/STATUS.md).
    /// </summary>
    public static class FontAssetBuilder
    {
        public const string OutDir = EditorPaths.FontsRoot + "/SDF";

        public const string FallbackAsset = "LiberationSans VI SDF";

        public static readonly (string ttf, string asset)[] Fonts =
        {
            ("Assets/TextMesh Pro/Fonts/LiberationSans.ttf", FallbackAsset),
            (EditorPaths.FontsRoot + "/LibreBaskerville-Variable.ttf", "LibreBaskerville SDF"),
            (EditorPaths.FontsRoot + "/LibreBaskerville-Italic-Variable.ttf", "LibreBaskerville Italic SDF"),
            (EditorPaths.FontsRoot + "/IMFellEnglishSC-Regular.ttf", "IMFellEnglishSC SDF"),
            (EditorPaths.FontsRoot + "/SpecialElite-Regular.ttf", "SpecialElite SDF"),
            (EditorPaths.FontsRoot + "/AtkinsonHyperlegible-Regular.ttf", "AtkinsonHyperlegible SDF"),
            (EditorPaths.FontsRoot + "/AtkinsonHyperlegible-Bold.ttf", "AtkinsonHyperlegible Bold SDF"),
        };

        /// <summary>ASCII, Latin-1, typographic punctuation and every precomposed Vietnamese letter.</summary>
        public static string Charset()
        {
            var sb = new StringBuilder();
            for (var c = 0x20; c <= 0x7E; c++) sb.Append((char)c);
            for (var c = 0xA0; c <= 0xFF; c++) sb.Append((char)c);
            sb.Append("ĂăĐđĨĩŨũƠơƯư");
            for (var c = 0x1EA0; c <= 0x1EF9; c++) sb.Append((char)c);
            sb.Append("‘’“”–—…•€£№†‡");
            return sb.ToString();
        }

        public const int SamplingPointSize = 44;
        public const int Padding = 5;
        public const int AtlasSize = 1024;

        public static string AssetPath(string assetName) => $"{OutDir}/{assetName}.asset";

        [MenuItem("Fogbound/Fonts/Rebuild TMP Font Assets (delete + recreate)", priority = 31)]
        public static void RebuildAll()
        {
            foreach (var (_, assetName) in Fonts) AssetDatabase.DeleteAsset(AssetPath(assetName));
            BuildAll();
        }

        [MenuItem("Fogbound/Fonts/Build TMP Font Assets", priority = 30)]
        public static void BuildAll()
        {
            System.IO.Directory.CreateDirectory(OutDir);
            var charset = Charset();
            foreach (var (ttf, assetName) in Fonts) Build(ttf, assetName, charset);

            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath(FallbackAsset));
            foreach (var (_, assetName) in Fonts.Where(f => f.asset != FallbackAsset))
            {
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath(assetName));
                if (fa == null || fallback == null) continue;
                fa.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };
                EditorUtility.SetDirty(fa);
            }
            AssetDatabase.SaveAssets();
        }

        private static void Build(string ttf, string assetName, string charset)
        {
            var path = AssetPath(assetName);
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (fa == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
                if (font == null)
                {
                    Debug.LogError($"[fonts] missing {ttf}");
                    return;
                }
                fa = TMP_FontAsset.CreateFontAsset(font, SamplingPointSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, true);
                fa.name = assetName;
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
            }
            fa.TryAddCharacters(charset, out _);
            var so = new SerializedObject(fa);
            so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            var missingCount = charset.Count(ch => !fa.HasCharacter(ch));
            Debug.Log($"[fonts] {assetName}: {fa.characterTable.Count} glyphs" + (missingCount > 0 ? $", {missingCount} not in font (served by fallback)" : ""));
        }
    }
}
