using System.IO;
using System.Linq;
using Fogbound.Runtime;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// One remote Addressables group per content pack (Assets/_Fogbound/Content/Packs/&lt;pack&gt;/: case JSON + art):
    /// Pack Together, LZ4, built to ServerData/[BuildTarget], loaded from "{PackPaths.CdnBase}/[BuildTarget]" (Remote
    /// Config cdn_base). Chapter 1 and the minis stay in StreamingAssets. Publishing: tools/publish_pack.md.
    /// </summary>
    public static class PackBuilder
    {
        public const string PacksRoot = EditorPaths.FogboundRoot + "/Content/Packs";
        public const string RemoteLoadPath = "{Fogbound.Runtime.PackPaths.CdnBase}/[BuildTarget]";
        public const string RemoteBuildPath = "ServerData/[BuildTarget]";

        public static string GroupName(string pack) => "Pack_" + pack;

        [MenuItem("Fogbound/Content/Build Pack Groups", priority = 40)]
        public static void BuildGroups()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) throw new System.InvalidOperationException("Addressables settings are missing.");
            var profiles = settings.profileSettings;
            profiles.SetValue(settings.activeProfileId, AddressableAssetSettings.kRemoteBuildPath, RemoteBuildPath);
            profiles.SetValue(settings.activeProfileId, AddressableAssetSettings.kRemoteLoadPath, RemoteLoadPath);
            // A remote catalog lets new packs be published without an app update.
            settings.BuildRemoteCatalog = true;
            settings.RemoteCatalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            settings.RemoteCatalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);

            if (!Directory.Exists(PacksRoot)) return;
            foreach (var dir in Directory.GetDirectories(PacksRoot))
            {
                var pack = Path.GetFileName(dir);
                var group = settings.FindGroup(GroupName(pack))
                            ?? settings.CreateGroup(GroupName(pack), false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                var schema = group.GetSchema<BundledAssetGroupSchema>();
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
                schema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
                schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
                schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
                group.GetSchema<ContentUpdateGroupSchema>().StaticContent = false;

                var label = PackPaths.Label(pack);
                settings.AddLabel(label);
                var assets = AssetDatabase.FindAssets("t:TextAsset t:Sprite t:Texture2D", new[] { $"{PacksRoot}/{pack}" })
                    .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p).ToArray();
                foreach (var path in assets)
                {
                    var entry = settings.CreateOrMoveEntry(AssetDatabase.AssetPathToGUID(path), group, false, false);
                    entry.address = Path.GetFileNameWithoutExtension(path);
                    entry.SetLabel(label, true, false, false);
                }
                Debug.Log($"[packs] {GroupName(pack)}: {assets.Length} asset(s), label {label}");
            }
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }
    }
}
