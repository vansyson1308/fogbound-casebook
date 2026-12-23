using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Fogbound.Services;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Debug = UnityEngine.Debug;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Player builds. Three configurations per store: Dev (development build, scripted store when no commerce URL is
    /// set), Internal (test tracks) and Release (store submission). Commands, variables and outputs:
    /// docs/release/BUILD_KIT.md. Headless, with the Editor closed and the right -buildTarget:
    /// Unity.exe -batchmode -nographics -projectPath UnityProject -buildTarget Android
    ///   -executeMethod Fogbound.EditorTools.BuildScripts.BuildAndroidRelease -quit -logFile Logs\build.log
    /// Everything is checked before the build starts. Player settings, build settings and the generated
    /// StreamingAssets/build_profile.json are put back afterwards, also when the build fails. Exit code 1 on failure.
    /// </summary>
    public static class BuildScripts
    {
        public enum Flavor { Dev, Internal, Release }

        public const string SteamDefine = "STEAM";
        public const string BundleId = "com.vansyson.fogbound";
        public const string ProfileAsset = "Assets/StreamingAssets/build_profile.json";
        public const string ManifestFile = "docs/release/release_manifest.json";

        // Release signing comes from the environment, never from the repo.
        public const string KeystoreEnv = "FOGBOUND_KEYSTORE";
        public const string KeystorePassEnv = "FOGBOUND_KEYSTORE_PASS";
        public const string KeyAliasEnv = "FOGBOUND_KEY_ALIAS";
        public const string KeyPassEnv = "FOGBOUND_KEY_PASS";
        public const string CommerceUrlEnv = "FOGBOUND_COMMERCE_URL";
        public const string AiUrlEnv = "FOGBOUND_AI_URL";
        public const string PrivacyUrlEnv = "FOGBOUND_PRIVACY_URL";
        public const string SupportUrlEnv = "FOGBOUND_SUPPORT_URL";
        public const string BuildNumberEnv = "FOGBOUND_BUILD_NUMBER";

        // Optional features. Off in every Internal and Release build; a Dev build may ask for them by short name.
        public const string FeaturesEnv = "FOGBOUND_FEATURES";
        public const string VoiceDefine = "FOGBOUND_VOICE";
        public const string GameCenterDefine = "FOGBOUND_GAMECENTER";

        /// <summary>Google Play's upper limit for versionCode.</summary>
        private const int MaxBuildNumber = 2100000000;

        public static string BuildsRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));

        // ---------- entry points (menu + -executeMethod) ----------

        /// <summary>Dev APK for `adb install`. Debug-signed unless the keystore variables are set.</summary>
        [MenuItem("Fogbound/Build/Android/Dev APK", priority = 90)]
        public static void BuildAndroid() => Run(() => BuildMobile(BuildTarget.Android, Flavor.Dev));

        [MenuItem("Fogbound/Build/Android/Internal AAB", priority = 91)]
        public static void BuildAndroidInternal() => Run(() => BuildMobile(BuildTarget.Android, Flavor.Internal));

        [MenuItem("Fogbound/Build/Android/Release AAB", priority = 92)]
        public static void BuildAndroidRelease() => Run(() => BuildMobile(BuildTarget.Android, Flavor.Release));

        /// <summary>Old name of <see cref="BuildAndroidRelease"/>, kept for existing scripts.</summary>
        public static void BuildAndroidBundle() => BuildAndroidRelease();

        [MenuItem("Fogbound/Build/iOS/Dev Xcode Project", priority = 93)]
        public static void BuildIOS() => Run(() => BuildMobile(BuildTarget.iOS, Flavor.Dev));

        [MenuItem("Fogbound/Build/iOS/Internal Xcode Project", priority = 94)]
        public static void BuildIOSInternal() => Run(() => BuildMobile(BuildTarget.iOS, Flavor.Internal));

        [MenuItem("Fogbound/Build/iOS/Release Xcode Project", priority = 95)]
        public static void BuildIOSRelease() => Run(() => BuildMobile(BuildTarget.iOS, Flavor.Release));

        /// <summary>Steam (Windows x64) with the STEAM define. IL2CPP when the module is installed, else Mono.</summary>
        [MenuItem("Fogbound/Build/Windows (Steam)", priority = 96)]
        public static void BuildWindows() => Run(BuildSteam);

        /// <summary>For a tree an Editor crash left behind; a normal build removes the file itself.</summary>
        [MenuItem("Fogbound/Build/Remove Leftover Build Profile", priority = 110)]
        public static void RemoveProfile()
        {
            AssetDatabase.DeleteAsset(ProfileAsset);
            var path = Path.Combine(ProjectRoot, ProfileAsset);
            File.Delete(path);
            File.Delete(path + ".meta");
        }

        // ---------- pack bundles (CDN), one command per platform ----------

        [MenuItem("Fogbound/Content/Build Pack Bundles/Android", priority = 41)]
        public static void BuildPacksAndroid() => BuildPacks(BuildTarget.Android);

        [MenuItem("Fogbound/Content/Build Pack Bundles/iOS", priority = 42)]
        public static void BuildPacksIOS() => BuildPacks(BuildTarget.iOS);

        [MenuItem("Fogbound/Content/Build Pack Bundles/Windows", priority = 43)]
        public static void BuildPacksWindows() => BuildPacks(BuildTarget.StandaloneWindows64);

        /// <summary>
        /// Builds the remote pack bundles + catalog for one platform into UnityProject/ServerData/&lt;BuildTarget&gt;/
        /// (upload per tools/publish_pack.md). Needs a real CDN address in PackPaths.DefaultCdnBase; Pack 1 is not
        /// among them, it ships inside the app.
        /// </summary>
        public static void BuildPacks(BuildTarget target) => Run(() =>
        {
            RequireActiveTarget(target);
            if (!PackBuilder.RemoteEnabled) Fail("no remote pack to build: PackPaths.DefaultCdnBase is still a placeholder");
            BuildAddressables(ServiceLocator.HasStorePackage);
            var dir = Path.Combine(ProjectRoot, "ServerData", target.ToString());
            var files = Directory.Exists(dir) ? Directory.GetFiles(dir) : Array.Empty<string>();
            Debug.Log($"[packs] {target}: {files.Length} file(s), {files.Sum(f => new FileInfo(f).Length) / 1024} KB in {dir}");
        });

        // ---------- mobile ----------

        private sealed class Plan
        {
            public string Version = "";
            public int Build;
            public string Commit = "";
            public bool Dirty;
            public string CommerceUrl = "";
            public string AiUrl = "";
            public string PrivacyUrl = "";
            public string SupportUrl = "";
            public string[] Features = Array.Empty<string>();
            public string ContentHash = "";
            public bool Signed;
        }

        private static void BuildMobile(BuildTarget target, Flavor flavor)
        {
            var started = DateTime.UtcNow;
            RequireActiveTarget(target);
            var plan = Prepare(target, flavor);
            var android = target == BuildTarget.Android;
            var folder = Path.Combine(BuildsRoot, android ? "Android" : "iOS");
            // Dev overwrites one file; the others get a folder per version, so an older build stays available.
            if (flavor != Flavor.Dev) folder = Path.Combine(folder, Channel(flavor), plan.Version);
            else if (!android) folder = Path.Combine(folder, "dev");
            if (Directory.Exists(folder) && (flavor != Flavor.Dev || !android)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            var artifact = Path.Combine(folder, android ? flavor == Flavor.Dev ? "fogbound.apk" : "fogbound.aab" : "xcode");

            using (var settings = new SettingsScope())
            {
                ApplyVersion(settings, plan);
                if (android) ApplyAndroid(settings, flavor, plan.Signed);
                // Without voice the app must not carry a microphone text: App Review asks what it is for.
                else if (!plan.Features.Contains(VoiceDefine))
                    settings.Set(() => PlayerSettings.iOS.microphoneUsageDescription, v => PlayerSettings.iOS.microphoneUsageDescription = v, "");
                BuildPlayer(target, flavor, plan, artifact);
            }

            var symbols = Directory.GetFiles(folder, "*symbols*.zip").Where(f => File.GetLastWriteTimeUtc(f) >= started).Select(Path.GetFileName).ToArray();
            WriteBuildInfo(Path.Combine(folder, "build_info.json"), target, flavor, plan, artifact, symbols);
            if (android && flavor == Flavor.Release && symbols.Length == 0)
                Fail($"the bundle was built but no native symbols archive is in {folder}; crash reports would be unreadable");
            Debug.Log($"[build] {flavor} {target} {plan.Version} ({plan.Build}) -> {artifact}");
        }

        /// <summary>Collects every reason not to build, before anything is changed. Throws with all of them.</summary>
        private static Plan Prepare(BuildTarget target, Flavor flavor)
        {
            var problems = new List<string>();
            var strict = flavor != Flavor.Dev;
            var release = flavor == Flavor.Release;
            var named = target == BuildTarget.Android ? NamedBuildTarget.Android : NamedBuildTarget.iOS;
            var plan = new Plan
            {
                CommerceUrl = Env(CommerceUrlEnv).TrimEnd('/'),
                AiUrl = Env(AiUrlEnv).TrimEnd('/'),
                PrivacyUrl = Env(PrivacyUrlEnv),
                SupportUrl = Env(SupportUrlEnv),
                ContentHash = TreeHash(EditorPaths.Content, true),
            };

            ReadGit(plan, flavor, problems);
            (plan.Version, plan.Build) = Number(target, strict, release, problems);

            // A release sells with both the store package and its receipt server, or is free with neither.
            if (!ServiceLocator.HasStorePackage)
            {
                if (plan.CommerceUrl.Length > 0)
                    problems.Add($"{CommerceUrlEnv} is set, but com.unity.purchasing is not in Packages/manifest.json: this release is free. Clear it, or follow docs/release/SELLING_PACK1.md");
            }
            else if (strict || plan.CommerceUrl.Length > 0) AddUrlProblem(problems, CommerceUrlEnv, plan.CommerceUrl, !strict);
            if (plan.AiUrl.Length > 0) AddUrlProblem(problems, AiUrlEnv, plan.AiUrl, !strict);
            // Pages for players: https in every configuration. The game hides the button of an empty one.
            if (release || plan.PrivacyUrl.Length > 0) AddUrlProblem(problems, PrivacyUrlEnv, plan.PrivacyUrl, false);
            if (release || plan.SupportUrl.Length > 0) AddUrlProblem(problems, SupportUrlEnv, plan.SupportUrl, false);
            plan.Features = Features(named, strict, problems);

            var id = PlayerSettings.GetApplicationIdentifier(named);
            if (id != BundleId) problems.Add($"package id is '{id}', expected '{BundleId}'");
            var steam = PlayerSettings.GetScriptingDefineSymbols(named).Split(';').Where(d => d.StartsWith(SteamDefine, StringComparison.Ordinal)).ToArray();
            if (steam.Length > 0) problems.Add($"desktop define(s) on {target}: {string.Join(", ", steam)}");

            var stale = UnsyncedContent(EditorPaths.RepoRoot);
            if (stale.Count > 0)
            {
                var text = $"content/ and the game differ in {stale.Count} file(s), run `python tools/sync_content.py`: {string.Join(", ", stale.Take(5))}";
                if (strict) problems.Add(text);
                else Debug.LogWarning("[build] " + text);
            }

            if (strict)
            {
                var dev = AssetDatabase.LoadAssetAtPath<DevConfig>(EditorPaths.ConfigRoot + "/DevConfig.asset");
                if (dev != null && !string.IsNullOrEmpty(dev.devToken)) problems.Add("DevConfig.asset holds a devToken");
                if (PlayerSettings.GetScriptingBackend(named) != ScriptingImplementation.IL2CPP) problems.Add("scripting backend is not IL2CPP");
                if (EditorUserBuildSettings.development || EditorUserBuildSettings.allowDebugging || EditorUserBuildSettings.connectProfiler
                    || EditorUserBuildSettings.buildWithDeepProfilingSupport)
                    problems.Add("development flags are ticked in Build Profiles (Development Build, Script Debugging, Autoconnect Profiler, Deep Profiling)");
            }
            if (target == BuildTarget.Android)
            {
                var signing = SigningProblems(Env(KeystoreEnv), Env(KeystorePassEnv), Env(KeyAliasEnv), Env(KeyPassEnv), EditorPaths.RepoRoot);
                plan.Signed = signing.Count == 0;
                if (strict)
                {
                    problems.AddRange(signing);
                    if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0) problems.Add("ARM64 is not among the target architectures");
                    if (release && SymbolSetting("level") == null) problems.Add("this Unity version has no known setting for native debug symbols (see BuildScripts.SymbolSetting)");
                }
                else if (!plan.Signed)
                {
                    Debug.LogWarning("[build] keystore variables are not usable: this APK is debug-signed (fine for adb install, refused by Play).");
                }
            }

            if (problems.Count > 0) Fail($"{flavor} {target} build refused:\n- " + string.Join("\n- ", problems));
            return plan;
        }

        /// <summary>
        /// Files of content/ whose copy in the project is missing or different: the build would hold other cases than its
        /// contentHash says. The full comparison (both directions, indexes) is content.synced in tools/release_check.py.
        /// </summary>
        public static List<string> UnsyncedContent(string repoRoot)
        {
            var content = Path.Combine(repoRoot, "content");
            var assets = Path.Combine(repoRoot, "UnityProject", "Assets");
            var streaming = Path.Combine(assets, "StreamingAssets");
            var packs = Path.Combine(assets, "_Fogbound", "Content", "Packs");
            var stale = new List<string>();

            void Compare(string folder, string pattern, Func<string, string> copyOf)
            {
                var root = Path.Combine(content, folder);
                if (!Directory.Exists(root)) return;
                foreach (var file in Directory.GetFiles(root, pattern, SearchOption.AllDirectories))
                {
                    var name = file.Substring(root.Length + 1);
                    var copy = copyOf(name);
                    if (Path.GetFileName(file).StartsWith(".", StringComparison.Ordinal)) continue;
                    if (copy == null || !File.Exists(copy) || !WithoutCarriageReturns(File.ReadAllBytes(file)).SequenceEqual(WithoutCarriageReturns(File.ReadAllBytes(copy))))
                        stale.Add(folder + "/" + name.Replace('\\', '/'));
                }
            }

            // A free case lives in StreamingAssets, a paid one in the folder of its pack.
            Compare("cases", "*.json", name =>
            {
                var free = Path.Combine(streaming, "cases", name);
                return File.Exists(free) || !Directory.Exists(packs) ? free : Directory.GetFiles(packs, name, SearchOption.AllDirectories).FirstOrDefault();
            });
            Compare("minis", "*.json", name => Path.Combine(streaming, "minis", name));
            Compare("strings", "*.json", name => Path.Combine(assets, "_Fogbound", "Localization", "Source", name));
            Compare("prompts", "*", name => Path.Combine(streaming, "prompts", name));
            return stale;
        }

        /// <summary>
        /// Features this build switches on, from FOGBOUND_FEATURES (for example "voice,gamecenter"). Build steps must ask
        /// here: extra defines reach the player's scripts only, so an #if in an Editor script does not see them.
        /// </summary>
        public static string[] RequestedFeatures() => ParseFeatures(Env(FeaturesEnv), out _);

        /// <summary>Short names to defines. Names that mean nothing end up in <paramref name="unknown"/>.</summary>
        public static string[] ParseFeatures(string value, out string[] unknown)
        {
            var names = value.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(n => n.ToLowerInvariant()).Distinct().ToArray();
            unknown = names.Where(n => FeatureDefine(n) == null).ToArray();
            return names.Select(FeatureDefine).Where(d => d != null).ToArray();
        }

        private static string FeatureDefine(string name) => name == "voice" ? VoiceDefine : name == "gamecenter" ? GameCenterDefine : null;

        private static string[] Features(NamedBuildTarget named, bool strict, List<string> problems)
        {
            var asked = ParseFeatures(Env(FeaturesEnv), out var unknown);
            var committed = PlayerSettings.GetScriptingDefineSymbols(named).Split(';').Where(d => d == VoiceDefine || d == GameCenterDefine).ToArray();
            if (unknown.Length > 0) problems.Add($"{FeaturesEnv} has unknown name(s): {string.Join(", ", unknown)}; use voice, gamecenter");
            if (strict && asked.Length > 0) problems.Add($"{FeaturesEnv} is for Dev builds only; clear it");
            if (strict && committed.Length > 0) problems.Add($"feature define(s) in Player Settings: {string.Join(", ", committed)}");
            return asked.Union(committed).ToArray();
        }

        private static void ReadGit(Plan plan, Flavor flavor, List<string> problems)
        {
            try
            {
                plan.Commit = Git("rev-parse HEAD");
                var changes = Git("status --porcelain");
                plan.Dirty = changes.Length > 0;
                if (plan.Dirty)
                {
                    var lines = changes.Split('\n');
                    var text = $"{lines.Length} uncommitted change(s): {string.Join(", ", lines.Take(5).Select(l => l.Trim()))}";
                    if (flavor == Flavor.Release) problems.Add(text);
                    else Debug.LogWarning("[build] " + text);
                }
                if (IsShallow())
                {
                    if (flavor != Flavor.Dev) problems.Add("shallow clone: the commit count is not a usable build number (run `git fetch --unshallow`)");
                    else Debug.LogWarning("[build] shallow clone: the build number is lower than the real one.");
                }
            }
            catch (BuildFailure e)
            {
                if (flavor != Flavor.Dev) problems.Add(e.Message);
                else Debug.LogWarning("[build] " + e.Message);
            }
        }

        /// <summary>
        /// major.minor from ProjectSettings + build number, e.g. 1.0.312. The number is FOGBOUND_BUILD_NUMBER when set,
        /// else the git commit count. A git failure is an error, never a low number.
        /// </summary>
        public static (string version, int code) Version()
        {
            int number;
            var explicitNumber = Env(BuildNumberEnv);
            if (explicitNumber.Length > 0)
            {
                if (!int.TryParse(explicitNumber, out number) || number < 1 || number > MaxBuildNumber)
                    throw new BuildFailure($"{BuildNumberEnv}='{explicitNumber}' is not a whole number between 1 and {MaxBuildNumber}");
            }
            else if (!int.TryParse(Git("rev-list --count HEAD"), out number) || number < 1)
            {
                throw new BuildFailure($"git gave no commit count; set {BuildNumberEnv}");
            }
            var parts = (PlayerSettings.bundleVersion ?? "").Split('.');
            var majorMinor = parts.Length >= 2 ? $"{parts[0]}.{parts[1]}" : "1.0";
            return ($"{majorMinor}.{number}", number);
        }

        private static (string, int) Number(BuildTarget target, bool strict, bool release, List<string> problems)
        {
            try
            {
                var (version, build) = Version();
                if (strict)
                {
                    var key = target == BuildTarget.Android ? "store_highest_build_android" : "store_highest_build_ios";
                    var highest = HighestStoreBuild(File.ReadAllText(Path.Combine(EditorPaths.RepoRoot, ManifestFile)), key);
                    if (highest == null && release) problems.Add($"{key} is not recorded in {ManifestFile} (0 if nothing was ever uploaded)");
                    else if (highest == null) Debug.LogWarning($"[build] {key} is not recorded in {ManifestFile}: the store may refuse build {build}.");
                    else if (build <= highest) problems.Add($"build number {build} is not above {highest}, the highest the store has seen; set {BuildNumberEnv}");
                }
                return (version, build);
            }
            catch (Exception e) when (e is BuildFailure || e is IOException || e is UnauthorizedAccessException || e is Newtonsoft.Json.JsonException)
            {
                problems.Add(e.Message);
                return ("", 0);
            }
        }

        /// <summary>The recorded number, or null while nobody has recorded one.</summary>
        public static int? HighestStoreBuild(string manifestJson, string key)
        {
            var value = JObject.Parse(manifestJson)["evidence"]?[key]?["value"];
            return value != null && value.Type == JTokenType.Integer ? value.Value<int>() : (int?)null;
        }

        private static void ApplyVersion(SettingsScope settings, Plan plan)
        {
            settings.Set(() => PlayerSettings.bundleVersion, v => PlayerSettings.bundleVersion = v, plan.Version);
            settings.Set(() => PlayerSettings.Android.bundleVersionCode, v => PlayerSettings.Android.bundleVersionCode = v, plan.Build);
            settings.Set(() => PlayerSettings.iOS.buildNumber, v => PlayerSettings.iOS.buildNumber = v, plan.Build.ToString());
        }

        private static void ApplyAndroid(SettingsScope settings, Flavor flavor, bool signed)
        {
            settings.Set(() => EditorUserBuildSettings.buildAppBundle, v => EditorUserBuildSettings.buildAppBundle = v, flavor != Flavor.Dev);
            settings.Set(() => EditorUserBuildSettings.exportAsGoogleAndroidProject, v => EditorUserBuildSettings.exportAsGoogleAndroidProject = v, false);
            settings.Set(() => PlayerSettings.Android.useCustomKeystore, v => PlayerSettings.Android.useCustomKeystore = v, signed);
            if (signed)
            {
                settings.Set(() => PlayerSettings.Android.keystoreName, v => PlayerSettings.Android.keystoreName = v, Env(KeystoreEnv));
                settings.Set(() => PlayerSettings.Android.keystorePass, v => PlayerSettings.Android.keystorePass = v, Env(KeystorePassEnv));
                settings.Set(() => PlayerSettings.Android.keyaliasName, v => PlayerSettings.Android.keyaliasName = v, Env(KeyAliasEnv));
                settings.Set(() => PlayerSettings.Android.keyaliasPass, v => PlayerSettings.Android.keyaliasPass = v, Env(KeyPassEnv));
            }
            if (flavor != Flavor.Release) return;
            SetSymbol(settings, "level", "SymbolTable");
            // The archive stays with the build record; the copy inside the bundle reaches Play without another upload.
            SetSymbol(settings, "format", "Zip, IncludeInBundle");
        }

        /// <summary>
        /// Target SDK stays on Automatic on purpose: Unity then uses the newest installed platform, and
        /// tools/release_check.py reads the number that really ended up in the artifact.
        /// DECISION: native symbols are set by reflection. Unity 6 keeps them in
        /// UnityEditor.Android.UserBuildSettings.DebugSymbols, inside the Android module's assembly; a direct reference
        /// would stop the Editor scripts from compiling on a machine without that module.
        /// </summary>
        private static PropertyInfo SymbolSetting(string name) =>
            AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UnityEditor.Android.UserBuildSettings+DebugSymbols", false))
                .FirstOrDefault(t => t != null)
                ?.GetProperty(name, BindingFlags.Public | BindingFlags.Static);

        private static void SetSymbol(SettingsScope settings, string name, string value)
        {
            var property = SymbolSetting(name);
            if (property == null) throw new BuildFailure($"DebugSymbols.{name} does not exist in this Unity version");
            object parsed;
            try
            {
                parsed = Enum.Parse(property.PropertyType, value);
            }
            catch (ArgumentException)
            {
                throw new BuildFailure($"DebugSymbols.{name} has no value '{value}' (known: {string.Join(", ", Enum.GetNames(property.PropertyType))})");
            }
            settings.Set(() => property.GetValue(null), v => property.SetValue(null, v), parsed);
        }

        /// <summary>Why the keystore variables cannot sign a store upload; empty when they can.</summary>
        public static List<string> SigningProblems(string keystore, string storePass, string alias, string keyPass, string repoRoot)
        {
            var problems = new List<string>();
            if (keystore.Length == 0) problems.Add($"{KeystoreEnv} is not set");
            else if (!File.Exists(keystore)) problems.Add($"{KeystoreEnv} does not point to a file");
            else
            {
                var full = Path.GetFullPath(keystore);
                if (string.Equals(Path.GetFileName(full), "debug.keystore", StringComparison.OrdinalIgnoreCase)) problems.Add($"{KeystoreEnv} is the Android debug keystore");
                if (full.StartsWith(Path.GetFullPath(repoRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    problems.Add($"{KeystoreEnv} is inside the repository; keep the key elsewhere");
            }
            if (storePass.Length == 0) problems.Add($"{KeystorePassEnv} is not set");
            if (alias.Length == 0) problems.Add($"{KeyAliasEnv} is not set");
            else if (string.Equals(alias, "androiddebugkey", StringComparison.OrdinalIgnoreCase)) problems.Add($"{KeyAliasEnv} is the Android debug key");
            if (keyPass.Length == 0) problems.Add($"{KeyPassEnv} is not set");
            return problems;
        }

        /// <summary>A number after a word (dev2) changes nothing.</summary>
        private static readonly char[] Digits = "0123456789".ToCharArray();

        private static readonly string[] DevLabels =
        {
            "dev", "develop", "development", "staging", "stage", "test", "testing", "qa", "local", "localhost", "sandbox", "preview", "ngrok",
            "trycloudflare", "invalid", "example", "stg", "uat", "nip", "sslip", "loca",
        };

        private static void AddUrlProblem(List<string> problems, string name, string url, bool dev)
        {
            var p = UrlProblem(url, dev);
            if (p.Length > 0) problems.Add(url.Length == 0 ? $"{name} is not set" : $"{name}='{url}': {p}");
        }

        /// <summary>
        /// Empty when players can reach the address, else why not. Same rules as url_problem in tools/release_check.py.
        /// A dev build may also use plain http to this machine.
        /// </summary>
        public static string UrlProblem(string url, bool dev)
        {
            if (string.IsNullOrWhiteSpace(url)) return "empty";
            if (Regex.IsMatch(url, @"REPLACE_WITH|CHANGE_?ME|YOUR[-_]|example\.(com|org|net)|placeholder|[<>\s]", RegexOptions.IgnoreCase)) return "placeholder";
            if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Host.Length == 0) return "not a URL";
            if (dev && u.IsLoopback && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps)) return "";
            if (u.Scheme != Uri.UriSchemeHttps) return "not https";
            if (u.UserInfo.Length > 0) return "contains credentials";
            if (u.Query.Length > 0 || u.Fragment.Length > 0) return "has a query or fragment";
            if (!u.IsDefaultPort) return $"port {u.Port}";
            if (u.HostNameType != UriHostNameType.Dns) return "IP address, not a host name";
            var host = u.Host.ToLowerInvariant().TrimEnd('.');
            var dot = host.LastIndexOf('.');
            if (dot < 0) return "not a public host";
            if (dev) return "";
            // "workers.dev" is Cloudflare's production domain; the last label is a TLD, never a hint of an environment.
            const string workers = ".workers.dev";
            var tld = host.Substring(dot + 1);
            var name = host.EndsWith(workers, StringComparison.Ordinal) ? host.Substring(0, host.Length - workers.Length) : host.Substring(0, dot);
            var labels = name.Split('.', '-').ToList();
            if (tld != "dev") labels.Add(tld);
            var bad = labels.Where(l => DevLabels.Contains(l.TrimEnd(Digits))).Distinct().ToArray();
            return bad.Length > 0 ? $"development host ({string.Join(", ", bad)})" : "";
        }

        // ---------- Windows (Steam) ----------

        private static void BuildSteam()
        {
            RequireActiveTarget(BuildTarget.StandaloneWindows64);
            var (version, build) = Version();
            var plan = new Plan { Version = version, Build = build, ContentHash = TreeHash(EditorPaths.Content, true), AiUrl = Env(AiUrlEnv).TrimEnd('/') };
            var problems = new List<string>();
            ReadGit(plan, Flavor.Internal, problems);
            plan.PrivacyUrl = Env(PrivacyUrlEnv);
            plan.SupportUrl = Env(SupportUrlEnv);
            foreach (var (name, url) in new[] { (AiUrlEnv, plan.AiUrl), (PrivacyUrlEnv, plan.PrivacyUrl), (SupportUrlEnv, plan.SupportUrl) })
                if (url.Length > 0) AddUrlProblem(problems, name, url, false);
            plan.Features = Features(NamedBuildTarget.Standalone, true, problems);
            if (problems.Count > 0) Fail("Windows build refused:\n- " + string.Join("\n- ", problems));

            var group = NamedBuildTarget.Standalone;
            // DECISION: Windows IL2CPP needs the "Windows Build Support (IL2CPP)" Unity module; fall back to Mono so a
            // Steam build always exists (the owner can add the module in Unity Hub — see docs/STATUS.md).
            var il2cpp = Directory.Exists(Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "windowsstandalonesupport", "Variations", "win64_player_nondevelopment_il2cpp"));
            var folder = Path.Combine(BuildsRoot, "Windows");
            var exe = Path.Combine(folder, "Fogbound.exe");
            using (var settings = new SettingsScope())
            {
                ApplyVersion(settings, plan);
                var defines = PlayerSettings.GetScriptingDefineSymbols(group).Split(';').Where(d => d.Length > 0).ToArray();
                if (!defines.Contains(SteamDefine))
                    settings.Set(() => PlayerSettings.GetScriptingDefineSymbols(group), v => PlayerSettings.SetScriptingDefineSymbols(group, v), string.Join(";", defines.Append(SteamDefine)));
                settings.Set(() => PlayerSettings.GetScriptingBackend(group), v => PlayerSettings.SetScriptingBackend(group, v),
                    il2cpp ? ScriptingImplementation.IL2CPP : ScriptingImplementation.Mono2x);
                settings.Set(() => PlayerSettings.fullScreenMode, v => PlayerSettings.fullScreenMode = v, FullScreenMode.FullScreenWindow);
                settings.Set(() => PlayerSettings.defaultScreenWidth, v => PlayerSettings.defaultScreenWidth = v, 1920);
                settings.Set(() => PlayerSettings.defaultScreenHeight, v => PlayerSettings.defaultScreenHeight = v, 1080);
                settings.Set(() => PlayerSettings.resizableWindow, v => PlayerSettings.resizableWindow = v, true);
                Directory.CreateDirectory(folder);
                BuildPlayer(BuildTarget.StandaloneWindows64, Flavor.Release, plan, exe);
            }
            // Lets the exe start outside the Steam client during development (Steamworks reads it next to the exe).
            File.WriteAllText(Path.Combine(folder, "steam_appid.txt"), SteamAppId());
            Debug.Log($"[build] Windows backend: {(il2cpp ? "IL2CPP" : "Mono (IL2CPP module not installed)")}");
        }

        private static string SteamAppId()
        {
            var type = Type.GetType("Fogbound.Services.SteamIds, Fogbound.Services");
            var field = type?.GetField("App");
            return field != null ? Convert.ToString(field.GetValue(null)) : "480";
        }

        // ---------- shared steps ----------

        /// <summary>
        /// Editor scripts only see UNITY_IOS / UNITY_ANDROID after a recompile for that target, and the iOS steps
        /// (usage strings, Speech and GameKit frameworks) sit behind UNITY_IOS. Switching and building in one go would
        /// skip them silently, so the switch is a step of its own.
        /// </summary>
        private static void RequireActiveTarget(BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target) return;
            if (Application.isBatchMode) Fail($"the active target is {EditorUserBuildSettings.activeBuildTarget}: start Unity with -buildTarget {CommandLineName(target)}");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target))
                Fail($"could not switch to {target} (is its build module installed?)");
            Fail($"switched the project to {target}. Wait for the scripts to recompile, then run the command again.");
        }

        private static string CommandLineName(BuildTarget target) => target == BuildTarget.StandaloneWindows64 ? "Win64" : target.ToString();

        private static void BuildAddressables(bool withPaidPacks)
        {
            PackBuilder.BuildGroups(withPaidPacks);
            AddressableAssetSettings.BuildPlayerContent(out var result);
            if (!string.IsNullOrEmpty(result.Error)) Fail("Addressables build failed: " + result.Error);
        }

        private static void BuildPlayer(BuildTarget target, Flavor flavor, Plan plan, string location)
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0) Fail("no scenes in Build Settings");
            try
            {
                WriteProfile(flavor, plan);
                // The tables players read are generated from content/strings; a stale one would show keys instead of text.
                LocalizationSetup.ImportTables();
                AssetDatabase.SaveAssets();
                // A Dev build has the scripted store, so its packs can be tested on a phone without the store package.
                BuildAddressables(flavor == Flavor.Dev || ServiceLocator.HasStorePackage);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = location,
                    target = target,
                    options = flavor == Flavor.Dev ? BuildOptions.Development : BuildOptions.None,
                    extraScriptingDefines = plan.Features,
                });
                var s = report.summary;
                Debug.Log($"[build] {target} {plan.Version} ({plan.Build}): {s.result} — {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} error(s), {s.totalTime}");
                if (s.result != BuildResult.Succeeded) Fail($"{target} build {s.result}");
                if (flavor != Flavor.Dev && (s.options & BuildOptions.Development) != 0) Fail("Unity produced a development build");
            }
            finally
            {
                RemoveProfile();
            }
        }

        /// <summary>Contract: docs/release/COMMERCE_CONTRACT.md, "Build profile".</summary>
        private static void WriteProfile(Flavor flavor, Plan plan)
        {
            var path = Path.Combine(ProjectRoot, ProfileAsset);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, new JObject
            {
                ["schema"] = 1,
                ["channel"] = Channel(flavor),
                ["commerceUrl"] = plan.CommerceUrl,
                ["aiUrl"] = plan.AiUrl,
                ["privacyUrl"] = plan.PrivacyUrl,
                ["supportUrl"] = plan.SupportUrl,
                ["version"] = plan.Version,
                ["build"] = plan.Build,
                ["commit"] = plan.Commit,
                ["contentHash"] = plan.ContentHash,
                ["builtAtUtc"] = UtcNow(),
            }.ToString());
            AssetDatabase.ImportAsset(ProfileAsset);
        }

        private static void WriteBuildInfo(string path, BuildTarget target, Flavor flavor, Plan plan, string artifact, string[] symbols)
        {
            var folder = Directory.Exists(artifact);
            var packages = Path.Combine(ProjectRoot, "Packages", "packages-lock.json");
            File.WriteAllText(path, new JObject
            {
                ["schema"] = 1,
                ["channel"] = Channel(flavor),
                ["target"] = target.ToString(),
                ["version"] = plan.Version,
                ["build"] = plan.Build,
                ["commit"] = plan.Commit,
                ["dirty"] = plan.Dirty,
                ["contentHash"] = plan.ContentHash,
                ["features"] = new JArray(plan.Features.Cast<object>().ToArray()),
                ["toolchain"] = new JObject { ["unity"] = Application.unityVersion, ["os"] = SystemInfo.operatingSystem },
                ["packagesLockSha256"] = File.Exists(packages) ? FileHash(packages) : null,
                ["builtAtUtc"] = UtcNow(),
                ["artifact"] = Path.GetFileName(artifact),
                // For an Xcode project: the hash of the folder as exported (see TreeHash).
                ["artifactSha256"] = folder ? TreeHash(artifact, false) : FileHash(artifact),
                ["sells"] = ServiceLocator.HasStorePackage,
                ["artifactBytes"] = folder ? (long?)null : new FileInfo(artifact).Length,
                ["packBytes"] = EmbeddedPackBytes(),
                ["symbols"] = new JArray(symbols.Cast<object>().ToArray()),
            }.ToString());
        }

        /// <summary>Size of the embedded packs' bundles, or null when none is found.</summary>
        private static long? EmbeddedPackBytes()
        {
            if (!Directory.Exists(Addressables.BuildPath)) return null;
            var bundles = Directory.GetFiles(Addressables.BuildPath, "*.bundle", SearchOption.AllDirectories)
                .Where(f => PackBuilder.EmbeddedPacks.Any(p => Path.GetFileName(f).StartsWith(PackBuilder.GroupName(p), StringComparison.OrdinalIgnoreCase))).ToArray();
            return bundles.Length == 0 ? (long?)null : bundles.Sum(f => new FileInfo(f).Length);
        }

        /// <summary>Changes a setting and puts the old value back on Dispose, last change first.</summary>
        private sealed class SettingsScope : IDisposable
        {
            private readonly Stack<Action> _undo = new Stack<Action>();

            public void Set<T>(Func<T> get, Action<T> set, T value)
            {
                var before = get();
                _undo.Push(() => set(before));
                set(value);
            }

            public void Dispose()
            {
                while (_undo.Count > 0)
                {
                    try
                    {
                        _undo.Pop()();
                    }
                    catch (Exception e)
                    {
                        Debug.LogException(e); // keep going: the other settings still have to be restored
                    }
                }
                AssetDatabase.SaveAssets();
            }
        }

        // ---------- helpers ----------

        private static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        private static string Channel(Flavor flavor) => flavor.ToString().ToLowerInvariant();

        private static string Env(string name) => (Environment.GetEnvironmentVariable(name) ?? "").Trim();

        private static string UtcNow() => DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// SHA-256 over a folder: for every file, in ordinal order of its path, "path NUL sha256 LF". content_hash in
        /// tools/release_check.py computes the same value for content/; change both together.
        /// </summary>
        public static string TreeHash(string root, bool normaliseLineEndings)
        {
            root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories)
                .Select(f => (name: f.Substring(root.Length + 1).Replace('\\', '/'), path: f))
                .Where(f => !Path.GetFileName(f.path).StartsWith(".", StringComparison.Ordinal) && Path.GetFileName(f.path) != "Thumbs.db")
                .ToArray();
            Array.Sort(files, (a, b) => string.CompareOrdinal(a.name, b.name));
            var list = new StringBuilder();
            foreach (var (name, path) in files)
            {
                var hash = normaliseLineEndings ? Hash(WithoutCarriageReturns(File.ReadAllBytes(path))) : FileHash(path);
                list.Append(name).Append('\0').Append(hash).Append('\n');
            }
            return Hash(Encoding.UTF8.GetBytes(list.ToString()));
        }

        /// <summary>CR LF becomes LF, so a Windows checkout has the same hash.</summary>
        private static byte[] WithoutCarriageReturns(byte[] data)
        {
            var output = new List<byte>(data.Length);
            for (var i = 0; i < data.Length; i++)
                if (data[i] != '\r' || i + 1 == data.Length || data[i + 1] != '\n') output.Add(data[i]);
            return output.ToArray();
        }

        private static string FileHash(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return Hex(sha.ComputeHash(stream));
        }

        private static string Hash(byte[] data)
        {
            using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(data));
        }

        private static string Hex(byte[] data) => BitConverter.ToString(data).Replace("-", "").ToLowerInvariant();

        private static bool IsShallow() => Git("rev-parse --is-shallow-repository") != "false";

        private static string Git(string arguments)
        {
            try
            {
                var psi = new ProcessStartInfo("git", arguments)
                {
                    WorkingDirectory = EditorPaths.RepoRoot,
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using (var p = Process.Start(psi))
                {
                    var output = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit();
                    if (p.ExitCode != 0) throw new BuildFailure($"`git {arguments}` failed with exit code {p.ExitCode}");
                    return output;
                }
            }
            catch (System.ComponentModel.Win32Exception e)
            {
                throw new BuildFailure($"git could not be started: {e.Message}");
            }
        }

        private sealed class BuildFailure : Exception
        {
            public BuildFailure(string message) : base(message) { }
        }

        private static void Fail(string message) => throw new BuildFailure(message);

        /// <summary>
        /// Runs a build and turns any failure into exit code 1 in batch mode. The exit comes last: EditorApplication.Exit
        /// ends the process at once, and by then every finally block has run.
        /// </summary>
        private static void Run(Action build)
        {
            try
            {
                build();
            }
            catch (Exception e)
            {
                Debug.LogError("[build] " + (e is BuildFailure ? e.Message : e.ToString()));
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }
    }
}
