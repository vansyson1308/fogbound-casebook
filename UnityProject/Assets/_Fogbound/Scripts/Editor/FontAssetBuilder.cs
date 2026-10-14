using System.Collections.Generic;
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
    /// (no runtime rasterisation for common text, and builds no longer rewrite the assets). 44 pt sampling.
    /// DECISION (M6): the period EN faces (IM Fell, Libre Baskerville, Special Elite, Atkinson) lack most Vietnamese
    /// letters, so each falls back to a VI-complete OFL face of the same role: Playfair Display SC (titles), Lora
    /// (body/chat), IBM Plex Mono (cards/transcript), Lexend (easy-read). FogboundTheme uses the VI faces as primaries
    /// when the language is Vietnamese. LiberationSans is no longer a fallback.
    /// </summary>
    public static class FontAssetBuilder
    {
        public const string OutDir = EditorPaths.FontsRoot + "/SDF";

        /// <summary>The retired M0 fallback; deleted by <see cref="BuildAll"/>.</summary>
        public const string LegacyFallbackAsset = "LiberationSans VI SDF";

        public const string ViTitle = "PlayfairDisplaySC SDF";
        public const string ViBody = "Lora SDF";
        public const string ViBodyItalic = "Lora Italic SDF";
        public const string ViCard = "IBMPlexMono SDF";
        public const string ViAccessible = "Lexend SDF";

        /// <summary>(ttf, asset name, VI fallback asset name or null for the VI faces themselves).</summary>
        public static readonly (string ttf, string asset, string viFallback)[] Fonts =
        {
            (EditorPaths.FontsRoot + "/PlayfairDisplaySC-Regular.ttf", ViTitle, null),
            (EditorPaths.FontsRoot + "/Lora-Variable.ttf", ViBody, null),
            (EditorPaths.FontsRoot + "/Lora-Italic-Variable.ttf", ViBodyItalic, null),
            (EditorPaths.FontsRoot + "/IBMPlexMono-Regular.ttf", ViCard, null),
            (EditorPaths.FontsRoot + "/Lexend-Variable.ttf", ViAccessible, null),
            (EditorPaths.FontsRoot + "/LibreBaskerville-Variable.ttf", "LibreBaskerville SDF", ViBody),
            (EditorPaths.FontsRoot + "/LibreBaskerville-Italic-Variable.ttf", "LibreBaskerville Italic SDF", ViBodyItalic),
            (EditorPaths.FontsRoot + "/IMFellEnglishSC-Regular.ttf", "IMFellEnglishSC SDF", ViTitle),
            (EditorPaths.FontsRoot + "/SpecialElite-Regular.ttf", "SpecialElite SDF", ViCard),
            (EditorPaths.FontsRoot + "/AtkinsonHyperlegible-Regular.ttf", "AtkinsonHyperlegible SDF", ViAccessible),
            (EditorPaths.FontsRoot + "/AtkinsonHyperlegible-Bold.ttf", "AtkinsonHyperlegible Bold SDF", ViAccessible),
        };

        public static IEnumerable<string> AllAssetNames => Fonts.Select(f => f.asset);

        /// <summary>
        /// ASCII, Latin-1, Latin Extended-A/B, combining diacritics, every precomposed Vietnamese letter and the
        /// typographic punctuation the strings use.
        /// </summary>
        public static string Charset()
        {
            var sb = new StringBuilder();
            void Range(int from, int to)
            {
                for (var c = from; c <= to; c++) sb.Append((char)c);
            }
            Range(0x20, 0x7E);
            Range(0xA0, 0xFF);
            Range(0x100, 0x17F);
            Range(0x180, 0x24F);
            Range(0x300, 0x36F);
            Range(0x1EA0, 0x1EF9);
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
            foreach (var assetName in AllAssetNames) AssetDatabase.DeleteAsset(AssetPath(assetName));
            BuildAll();
        }

        [MenuItem("Fogbound/Fonts/Build TMP Font Assets", priority = 30)]
        public static void BuildAll()
        {
            System.IO.Directory.CreateDirectory(OutDir);
            var charset = Charset();
            foreach (var (ttf, assetName, _) in Fonts) Build(ttf, assetName, charset);

            foreach (var (_, assetName, viFallback) in Fonts)
            {
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath(assetName));
                if (fa == null) continue;
                var fallback = viFallback == null ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath(viFallback));
                fa.fallbackFontAssetTable = fallback == null ? new List<TMP_FontAsset>() : new List<TMP_FontAsset> { fallback };
                EditorUtility.SetDirty(fa);
            }
            AssetDatabase.DeleteAsset(AssetPath(LegacyFallbackAsset));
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
            // A full VI charset overflows one atlas; persist the extra multi-atlas pages as sub-assets.
            for (var i = 0; i < fa.atlasTextures.Length; i++)
            {
                var tex = fa.atlasTextures[i];
                if (tex == null || AssetDatabase.Contains(tex)) continue;
                tex.name = $"{assetName} Atlas {i}";
                AssetDatabase.AddObjectToAsset(tex, fa);
            }
            var so = new SerializedObject(fa);
            so.FindProperty("m_ClearDynamicDataOnBuild").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
            var missingCount = charset.Count(ch => !fa.HasCharacter(ch));
            Debug.Log($"[fonts] {assetName}: {fa.characterTable.Count} glyphs, {fa.atlasTextures.Length} atlas(es)" + (missingCount > 0 ? $", {missingCount} not in font (served by fallback)" : ""));
        }
    }
}
