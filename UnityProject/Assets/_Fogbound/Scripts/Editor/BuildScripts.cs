using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Headless builds: Unity.exe -batchmode -projectPath UnityProject -executeMethod Fogbound.EditorTools.BuildScripts.BuildAndroid -quit
    /// Addressables (Localization tables) are built first. Exit code 1 on failure in batch mode.
    /// </summary>
    public static class BuildScripts
    {
        public static string BuildsRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));

        [MenuItem("Fogbound/Build/Android APK", priority = 90)]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, Path.Combine(BuildsRoot, "Android", "fogbound.apk"));
        }

        /// <summary>Play Store upload format. Uses the keystore configured in Player Settings (debug key if none).</summary>
        [MenuItem("Fogbound/Build/Android App Bundle (AAB)", priority = 90)]
        public static void BuildAndroidBundle()
        {
            EditorUserBuildSettings.buildAppBundle = true;
            try
            {
                Build(BuildTarget.Android, Path.Combine(BuildsRoot, "Android", "fogbound.aab"));
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = false;
            }
        }

        [MenuItem("Fogbound/Build/Windows", priority = 91)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, Path.Combine(BuildsRoot, "Windows", "Fogbound.exe"));

        [MenuItem("Fogbound/Build/iOS (Xcode project)", priority = 92)]
        public static void BuildIOS() => Build(BuildTarget.iOS, Path.Combine(BuildsRoot, "iOS"));

        private static void Build(BuildTarget target, string location)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) Fail("no scenes in Build Settings");

            AddressableAssetSettings.BuildPlayerContent(out var addressables);
            if (!string.IsNullOrEmpty(addressables.Error)) Fail("Addressables build failed: " + addressables.Error);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[build] {target}: {s.result} — {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} error(s), {s.totalTime}");
            if (s.result != BuildResult.Succeeded) Fail($"{target} build {s.result}");
        }

        private static void Fail(string message)
        {
            Debug.LogError("[build] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new InvalidOperationException(message);
        }
    }
}
