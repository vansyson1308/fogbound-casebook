using System.IO;
using Fogbound.Runtime;
using Fogbound.Services;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>Creates/updates the config assets: FogboundTheme, ServiceLocator, DevConfig.</summary>
    public static class ProjectAssets
    {
        public const string ThemePath = EditorPaths.ConfigRoot + "/FogboundTheme.asset";
        public const string LocatorPath = EditorPaths.ConfigRoot + "/ServiceLocator.asset";
        public const string DevConfigPath = EditorPaths.ConfigRoot + "/DevConfig.asset";

        [MenuItem("Fogbound/Setup/Create Config Assets", priority = 50)]
        public static void EnsureAll()
        {
            Directory.CreateDirectory(EditorPaths.ConfigRoot);
            var dev = LoadOrCreate<DevConfig>(DevConfigPath);
            var locator = LoadOrCreate<ServiceLocator>(LocatorPath);
            var so = new SerializedObject(locator);
            so.FindProperty("devConfig").objectReferenceValue = dev;
            so.ApplyModifiedPropertiesWithoutUndo();

            var theme = LoadOrCreate<FogboundTheme>(ThemePath);
            theme.title = Font("IMFellEnglishSC SDF");
            theme.body = Font("LibreBaskerville SDF");
            theme.bodyItalic = Font("LibreBaskerville Italic SDF");
            theme.card = Font("SpecialElite SDF");
            theme.accessible = Font("AtkinsonHyperlegible SDF");
            theme.accessibleBold = Font("AtkinsonHyperlegible Bold SDF");
            theme.viTitle = Font("PlayfairDisplaySC SDF");
            theme.viBody = Font("Lora SDF");
            theme.viBodyItalic = Font("Lora Italic SDF");
            theme.viCard = Font("IBMPlexMono SDF");
            theme.viAccessible = Font("Lexend SDF");
            theme.viAccessibleBold = Font("Lexend SDF");
            EditorUtility.SetDirty(theme);
            EditorUtility.SetDirty(locator);
            EditorUtility.SetDirty(dev);
            AssetDatabase.SaveAssets();
        }

        public static FogboundTheme Theme => AssetDatabase.LoadAssetAtPath<FogboundTheme>(ThemePath);
        public static ServiceLocator Locator => AssetDatabase.LoadAssetAtPath<ServiceLocator>(LocatorPath);

        private static TMP_FontAsset Font(string name) =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetBuilder.AssetPath(name));

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
