using UnityEditor;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Import rules for Assets/_Fogbound/Art (Design Bible §5.8): sprites, sRGB, max 2048, centre pivot,
    /// ASTC 6×6 for Scenes/Chars/Engravings and 4×4 for Evidence/UI/Brand on mobile. Applied on every (re)import.
    /// Rules go by folder, so the Pack 1 and Christmas engravings (portrait_c04_*, portrait_c05_*, portrait_c05l_*,
    /// portrait_c06_*) get exactly the settings of portrait_c01..c03.
    /// </summary>
    public sealed class ArtImportRules : AssetPostprocessor
    {
        public const int MaxSize = 2048;
        public const int CardFrameBorder = 96;

        /// <summary>9-slice borders of the generated chrome (tools/make_ui_chrome.py).</summary>
        public static readonly System.Collections.Generic.Dictionary<string, int> ChromeBorders = new System.Collections.Generic.Dictionary<string, int>
        {
            { "ui_btn_brass.png", 40 },
            { "ui_btn_paper.png", 40 },
            { "ui_panel_frame.png", 56 },
        };

        public static bool Applies(string path) =>
            path.StartsWith(EditorPaths.ArtRoot + "/") && path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);

        /// <summary>The Art sub-folder of a path ("Scenes", "UI", …).</summary>
        public static string Group(string path)
        {
            var rest = path.Substring(EditorPaths.ArtRoot.Length + 1);
            var slash = rest.IndexOf('/');
            return slash < 0 ? "" : rest.Substring(0, slash);
        }

        public static TextureImporterFormat MobileFormat(string group) =>
            group == "Scenes" || group == "Chars" || group == "Engravings" ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;

        /// <summary>Evidence id prefixes that SpriteAtlasBuilder packs. Add a prefix here together with its atlas.</summary>
        public static readonly string[] AtlasedEvidence = { "ev_c01_", "ev_arc_", "ev_c02_", "ev_c03_" };

        /// <summary>Glass overlays of the suspect portrait (batch B13, 768×1152 with alpha).</summary>
        public static bool IsPortraitCrack(string path) =>
            Group(path) == "UI" && System.IO.Path.GetFileName(path).StartsWith("ui_portrait_crack_", System.StringComparison.Ordinal);

        /// <summary>
        /// Textures packed into a Sprite Atlas (UI, 256-px evidence icons) import uncompressed: the atlas compresses
        /// per platform, and pre-compressed sources would be compressed twice.
        /// DECISION (M7): the crack overlays stand alone (three 768×1152 panes would take a sixth of the UI atlas and only
        /// one shows at a time), and an evidence icon counts as atlased only if its case has an atlas. Before, a Pack 1 or
        /// Christmas icon would have shipped as raw RGBA32.
        /// </summary>
        public static bool Atlased(string path)
        {
            var group = Group(path);
            if (group == "UI") return !IsPortraitCrack(path);
            if (group != "Evidence" || !path.EndsWith("_256.png", System.StringComparison.OrdinalIgnoreCase)) return false;
            var file = System.IO.Path.GetFileName(path);
            return System.Array.Exists(AtlasedEvidence, prefix => file.StartsWith(prefix, System.StringComparison.Ordinal));
        }

        /// <summary>
        /// DECISION: no mipmaps anywhere. Scenes had them (they are zoomed out in landscape), but a non-power-of-two
        /// texture with mipmaps silently imported as RGBA32 instead of ASTC — 8 MB per scene in the build. Bilinear
        /// sampling at the ~0.6× landscape fit looks fine on the painted art.
        /// </summary>
        public static bool Mipmaps(string group) => false;

        private void OnPreprocessTexture()
        {
            if (!Applies(assetPath)) return;
            var group = Group(assetPath);
            var ti = (TextureImporter)assetImporter;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.sRGBTexture = true;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = Mipmaps(group);
            ti.maxTextureSize = MaxSize;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = assetPath.Contains("_tile") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            // Card frames are drawn 9-sliced at any card size.
            if (System.IO.Path.GetFileName(assetPath).StartsWith("ui_card_frame_")) ti.spriteBorder = new Vector4(CardFrameBorder, CardFrameBorder, CardFrameBorder, CardFrameBorder);
            if (ChromeBorders.TryGetValue(System.IO.Path.GetFileName(assetPath), out var chrome)) ti.spriteBorder = new Vector4(chrome, chrome, chrome, chrome);

            if (Atlased(assetPath))
            {
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.ClearPlatformTextureSettings("Android");
                ti.ClearPlatformTextureSettings("iPhone");
                return;
            }
            ti.textureCompression = TextureImporterCompression.Compressed;
            foreach (var platform in new[] { "Android", "iPhone" })
            {
                ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                {
                    name = platform,
                    overridden = true,
                    maxTextureSize = MaxSize,
                    format = MobileFormat(group),
                    compressionQuality = 50,
                });
            }
        }

        [MenuItem("Fogbound/Art/Reimport Art", priority = 20)]
        public static void ReimportArt()
        {
            AssetDatabase.ImportAsset(EditorPaths.ArtRoot, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Debug.Log("[art] reimported " + EditorPaths.ArtRoot);
        }
    }
}
