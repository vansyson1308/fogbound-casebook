using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Sprite Atlas v2 assets. Scenes are never atlased. DECISION: evidence icons are atlased per case from their
    /// 256-px versions (Evidence = Case 1 + arc, shipped in-build; Evidence_c02/_c03 travel with their packs), because
    /// one atlas of every case's icons would exceed 4096².
    /// </summary>
    public static class SpriteAtlasBuilder
    {
        public const string AtlasDir = EditorPaths.ArtRoot + "/Atlases";

        [MenuItem("Fogbound/Art/Build Sprite Atlases", priority = 21)]
        public static void BuildAll()
        {
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            Directory.CreateDirectory(AtlasDir);

            var evidence = Pngs(EditorPaths.ArtRoot + "/Evidence").Where(p => p.EndsWith("_256.png")).ToArray();
            Build("Evidence", evidence.Where(p => p.Contains("/ev_c01_") || p.Contains("/ev_arc_")), 2048, TextureImporterFormat.ASTC_4x4);
            Build("Evidence_c02", evidence.Where(p => p.Contains("/ev_c02_")), 2048, TextureImporterFormat.ASTC_4x4);
            Build("Evidence_c03", evidence.Where(p => p.Contains("/ev_c03_")), 2048, TextureImporterFormat.ASTC_4x4);
            Build("UI", Pngs(EditorPaths.ArtRoot + "/UI").Where(ArtImportRules.Atlased), 4096, TextureImporterFormat.ASTC_4x4);
            AssetDatabase.SaveAssets();
            Debug.Log("[art] sprite atlases built in " + AtlasDir);
        }

        private static IEnumerable<string> Pngs(string folder) =>
            AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == folder && p.EndsWith(".png"))
                .OrderBy(p => p);

        private static void Build(string name, IEnumerable<string> texturePaths, int maxSize, TextureImporterFormat mobileFormat)
        {
            var path = $"{AtlasDir}/{name}.spriteatlasv2";
            var asset = new SpriteAtlasAsset();
            var objects = texturePaths.Select(p => (Object)AssetDatabase.LoadAssetAtPath<Texture2D>(p)).Where(o => o != null).ToArray();
            asset.Add(objects);
            SpriteAtlasAsset.Save(asset, path);
            Object.DestroyImmediate(asset);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            importer.includeInBuild = true;
            importer.packingSettings = new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4, blockOffset = 1 };
            importer.textureSettings = new SpriteAtlasTextureSettings { generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear, readable = false };
            importer.SetPlatformSettings(new TextureImporterPlatformSettings { name = "DefaultTexturePlatform", maxTextureSize = maxSize, format = TextureImporterFormat.Automatic });
            foreach (var platform in new[] { "Android", "iPhone" })
                importer.SetPlatformSettings(new TextureImporterPlatformSettings { name = platform, overridden = true, maxTextureSize = maxSize, format = mobileFormat });
            importer.SaveAndReimport();
            Debug.Log($"[art] {name}: {objects.Length} sprites");
        }
    }
}
