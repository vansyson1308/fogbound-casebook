using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Headless builds: Unity.exe -batchmode -projectPath UnityProject -executeMethod Fogbound.EditorTools.BuildScripts.BuildAndroidBundle -quit
    /// Addressables (Localization tables, packs) are built first. Version = ProjectSettings major.minor + git commit
    /// count (also the Android versionCode). Outputs under UnityProject/Builds/. Exit code 1 on failure in batch mode.
    /// </summary>
    public static class BuildScripts
    {
        public const string SteamDefine = "STEAM";

        // Release signing comes from the environment, never from the repo.
        public const string KeystoreEnv = "FOGBOUND_KEYSTORE";
        public const string KeystorePassEnv = "FOGBOUND_KEYSTORE_PASS";
        public const string KeyAliasEnv = "FOGBOUND_KEY_ALIAS";
        public const string KeyPassEnv = "FOGBOUND_KEY_PASS";

        public static string BuildsRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));

        [MenuItem("Fogbound/Build/Android APK", priority = 90)]
        public static void BuildAndroid()
        {
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, Path.Combine(BuildsRoot, "Android", "fogbound.apk"));
        }

        /// <summary>Play Store upload format, signed with the release keystore from env vars (debug key if unset).</summary>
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

        /// <summary>Steam (Windows x64) with the STEAM define. IL2CPP when the module is installed, else Mono.</summary>
        [MenuItem("Fogbound/Build/Windows (Steam)", priority = 91)]
        public static void BuildWindows()
        {
            var group = NamedBuildTarget.Standalone;
            var defines = PlayerSettings.GetScriptingDefineSymbols(group);
            var withSteam = defines.Split(';').Where(d => d.Length > 0).Append(SteamDefine).Distinct().ToArray();
            PlayerSettings.SetScriptingDefineSymbols(group, string.Join(";", withSteam));
            // DECISION: Windows IL2CPP needs the "Windows Build Support (IL2CPP)" Unity module; fall back to Mono so a
            // Steam build always exists (the owner can add the module in Unity Hub — see docs/STATUS.md).
            var il2cpp = Directory.Exists(Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "windowsstandalonesupport", "Variations", "win64_player_nondevelopment_il2cpp"));
            PlayerSettings.SetScriptingBackend(group, il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            var exe = Path.Combine(BuildsRoot, "Windows", "Fogbound.exe");
            Build(BuildTarget.StandaloneWindows64, exe);
            // Lets the exe start outside the Steam client during development (Steamworks reads it next to the exe).
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(exe)!, "steam_appid.txt"), SteamAppId());
            Debug.Log($"[build] Windows backend: {(il2cpp ? "IL2CPP" : "Mono (IL2CPP module not installed)")}");
        }

        [MenuItem("Fogbound/Build/iOS (Xcode project)", priority = 92)]
        public static void BuildIOS() => Build(BuildTarget.iOS, Path.Combine(BuildsRoot, "iOS"));

        // ---------- pack bundles (CDN), one command per platform ----------

        [MenuItem("Fogbound/Content/Build Pack Bundles/Android", priority = 41)]
        public static void BuildPacksAndroid() => BuildPacks(BuildTarget.Android);

        [MenuItem("Fogbound/Content/Build Pack Bundles/iOS", priority = 42)]
        public static void BuildPacksIOS() => BuildPacks(BuildTarget.iOS);

        [MenuItem("Fogbound/Content/Build Pack Bundles/Windows", priority = 43)]
        public static void BuildPacksWindows() => BuildPacks(BuildTarget.StandaloneWindows64);

        /// <summary>
        /// Builds the remote pack bundles + catalog for one platform into UnityProject/ServerData/&lt;BuildTarget&gt;/
        /// (upload per tools/publish_pack.md). Addressables only builds for the active target, so this switches to it
        /// and, inside the Editor, back to the previous target afterwards.
        /// </summary>
        public static void BuildPacks(BuildTarget target)
        {
            var previous = EditorUserBuildSettings.activeBuildTarget;
            if (previous != target && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target))
                Fail($"could not switch to {target} (is its build module installed?)");
            try
            {
                PackBuilder.BuildGroups();
                AddressableAssetSettings.BuildPlayerContent(out var result);
                if (!string.IsNullOrEmpty(result.Error)) Fail($"{target} pack build failed: " + result.Error);
                var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ServerData", target.ToString()));
                var files = Directory.Exists(dir) ? Directory.GetFiles(dir) : Array.Empty<string>();
                Debug.Log($"[packs] {target}: {files.Length} file(s), {files.Sum(f => new FileInfo(f).Length) / 1024} KB in {dir}");
            }
            finally
            {
                if (!Application.isBatchMode && previous != target)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(previous), previous);
            }
        }

        /// <summary>major.minor from ProjectSettings + git commit count, e.g. 1.0.312; the count is the Android versionCode.</summary>
        public static (string version, int code) Version()
        {
            var parts = (PlayerSettings.bundleVersion ?? "1.0").Split('.');
            var majorMinor = parts.Length >= 2 ? $"{parts[0]}.{parts[1]}" : "1.0";
            var count = GitCommitCount();
            return ($"{majorMinor}.{count}", Math.Max(1, count));
        }

        private static void Build(BuildTarget target, string location)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) Fail("no scenes in Build Settings");
            // Addressables (and so Localization tables) build for the active target: switch first, or the player
            // ships another platform's catalog and no locale loads.
            if (EditorUserBuildSettings.activeBuildTarget != target)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target);

            var (version, code) = Version();
            PlayerSettings.bundleVersion = version;
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.iOS.buildNumber = code.ToString();
            if (target == BuildTarget.Android) ApplyAndroidSigning();

            PackBuilder.BuildGroups();
            AddressableAssetSettings.BuildPlayerContent(out var addressables);
            if (!string.IsNullOrEmpty(addressables.Error)) Fail("Addressables build failed: " + addressables.Error);

            Directory.CreateDirectory(Path.GetDirectoryName(location)!);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = location,
                target = target,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"[build] {target} {version} ({code}): {s.result} — {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} error(s), {s.totalTime}");
            if (s.result != BuildResult.Succeeded) Fail($"{target} build {s.result}");
        }

        private static void ApplyAndroidSigning()
        {
            var keystore = Environment.GetEnvironmentVariable(KeystoreEnv);
            if (string.IsNullOrEmpty(keystore) || !File.Exists(keystore))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning($"[build] {KeystoreEnv} not set: Android build is debug-signed (not uploadable to Play).");
                return;
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystore;
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable(KeystorePassEnv) ?? "";
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable(KeyAliasEnv) ?? "";
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable(KeyPassEnv) ?? "";
        }

        private static string SteamAppId()
        {
            var type = Type.GetType("Fogbound.Services.SteamIds, Fogbound.Services");
            var field = type?.GetField("App");
            return field != null ? Convert.ToString(field.GetValue(null)) : "480";
        }

        private static int GitCommitCount()
        {
            try
            {
                var psi = new ProcessStartInfo("git", "rev-list --count HEAD")
                {
                    WorkingDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..")),
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using var p = Process.Start(psi);
                var output = p!.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return int.TryParse(output, out var n) ? n : 1;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[build] git not available for versioning: {e.Message}");
                return 1;
            }
        }

        private static void Fail(string message)
        {
            Debug.LogError("[build] " + message);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            throw new InvalidOperationException(message);
        }
    }
}
