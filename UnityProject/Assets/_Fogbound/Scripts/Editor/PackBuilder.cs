using System.IO;
using System.Linq;
using Fogbound.Core;
using Fogbound.Runtime;
using Fogbound.Services;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// One Addressables group per content pack (Assets/_Fogbound/Content/Packs/&lt;pack&gt;/: case JSON + art): Pack
    /// Together, LZ4, label "pack:&lt;pack&gt;". Chapter 1 and the minis stay in StreamingAssets.
    /// DECISION: in a release that sells, Pack 1 ships inside the app (local paths), so a buyer needs no download and can play
    /// offline. Every other pack is remote: "{PackPaths.CdnBase}/[BuildTarget]", built to ServerData/[BuildTarget].
    /// While PackPaths.DefaultCdnBase is a placeholder there is no remote catalog and remote packs are left out of the
    /// build, so the app never contacts a host that does not exist.
    /// To undo: take the pack out of <see cref="EmbeddedPacks"/>, set a real DefaultCdnBase, run Build Pack Groups.
    /// Size cost of the embedded pack: unknown until its final art lands; every build writes the measured value to
    /// build_info.json (packBytes).
    /// </summary>
    public static class PackBuilder
    {
        public const string PacksRoot = EditorPaths.FogboundRoot + "/Content/Packs";
        public const string RemoteLoadPath = "{Fogbound.Runtime.PackPaths.CdnBase}/[BuildTarget]";
        public const string RemoteBuildPath = "ServerData/[BuildTarget]";

        public static readonly string[] EmbeddedPacks = { StoreCatalog.Pack1 };

        /// <summary>
        /// Addressables reads the catalog address at start-up, before Remote Config, so only the address compiled into
        /// the app counts here.
        /// </summary>
        public static bool RemoteEnabled => BuildScripts.UrlProblem(PackPaths.DefaultCdnBase, false).Length == 0;

        public static string GroupName(string pack) => "Pack_" + pack;

        [MenuItem("Fogbound/Content/Build Pack Groups", priority = 40)]
        public static void BuildGroups() => BuildGroups(ServiceLocator.HasStorePackage);

        /// <param name="sellable">
        /// False for a release without a store: its paid packs stay out of the app. Nobody could open them, and a store
        /// reviewer would find cases the listing does not mention.
        /// </param>
        public static void BuildGroups(bool sellable)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) throw new System.InvalidOperationException("Addressables settings are missing.");
            var profiles = settings.profileSettings;
            profiles.SetValue(settings.activeProfileId, AddressableAssetSettings.kRemoteBuildPath, RemoteBuildPath);
            profiles.SetValue(settings.activeProfileId, AddressableAssetSettings.kRemoteLoadPath, RemoteLoadPath);
            // A remote catalog lets new packs be published without an app update.
            var remote = RemoteEnabled;
            settings.BuildRemoteCatalog = remote;
            SetPath(settings, settings.RemoteCatalogBuildPath, AddressableAssetSettings.kRemoteBuildPath);
            SetPath(settings, settings.RemoteCatalogLoadPath, AddressableAssetSettings.kRemoteLoadPath);

            if (!Directory.Exists(PacksRoot)) return;
            foreach (var dir in Directory.GetDirectories(PacksRoot))
            {
                var pack = Path.GetFileName(dir);
                var embedded = EmbeddedPacks.Contains(pack);
                var group = settings.FindGroup(GroupName(pack))
                            ?? settings.CreateGroup(GroupName(pack), false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                var schema = group.GetSchema<BundledAssetGroupSchema>();
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
                schema.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
                schema.IncludeInBuild = embedded ? sellable : remote;
                SetPath(settings, schema.BuildPath, embedded ? AddressableAssetSettings.kLocalBuildPath : AddressableAssetSettings.kRemoteBuildPath);
                SetPath(settings, schema.LoadPath, embedded ? AddressableAssetSettings.kLocalLoadPath : AddressableAssetSettings.kRemoteLoadPath);
                group.GetSchema<ContentUpdateGroupSchema>().StaticContent = embedded;
                EditorUtility.SetDirty(group);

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
                var place = embedded ? sellable ? "in the app" : "left out (this release sells nothing)" : remote ? "remote" : "left out (no CDN configured)";
                Debug.Log($"[packs] {GroupName(pack)}: {assets.Length} asset(s), label {label}, {place}");
            }
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        private static void SetPath(AddressableAssetSettings settings, ProfileValueReference path, string variable)
        {
            if (!path.SetVariableByName(settings, variable))
                throw new System.InvalidOperationException($"Addressables profile has no variable '{variable}'.");
        }
    }
}
