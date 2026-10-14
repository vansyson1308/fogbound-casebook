using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Runs EditMode/PlayMode tests from a menu (or MCP) and writes a plain-text summary to
    /// UnityProject/Logs/tests/&lt;mode&gt;.txt — survives the PlayMode domain reload via [InitializeOnLoad].
    /// </summary>
    [InitializeOnLoad]
    public static class TestRunnerBridge
    {
        private const string ModeKey = "fogbound.tests.mode";

        public static string SummaryDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "tests"));

        static TestRunnerBridge()
        {
            ScriptableObject.CreateInstance<TestRunnerApi>().RegisterCallbacks(new SummaryWriter());
        }

        [MenuItem("Fogbound/Tests/Run EditMode", priority = 80)]
        public static void RunEditMode() => Run(TestMode.EditMode);

        [MenuItem("Fogbound/Tests/Run PlayMode", priority = 81)]
        public static void RunPlayMode() => Run(TestMode.PlayMode);

        public static void Run(TestMode mode)
        {
            Directory.CreateDirectory(SummaryDir);
            File.WriteAllText(Path.Combine(SummaryDir, mode + ".txt"), $"RUNNING {DateTime.Now:O}\n");
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.Execute(new ExecutionSettings(new Filter { testMode = mode }) { runSynchronously = mode == TestMode.EditMode });
        }

        /// <summary>Runs PlayMode tests by group (namespace/class) name, including [Explicit] ones like the store capture.</summary>
        [MenuItem("Fogbound/Store/Capture Store Screenshots", priority = 85)]
        public static void CaptureStoreScreenshots() => RunPlayModeTests("Fogbound.Tests.PlayMode.StoreShots");

        public static void RunPlayModeTests(params string[] groupNames)
        {
            Directory.CreateDirectory(SummaryDir);
            File.WriteAllText(Path.Combine(SummaryDir, TestMode.PlayMode + ".txt"), $"RUNNING {DateTime.Now:O}\n");
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.PlayMode, groupNames = groupNames }));
        }

        private sealed class SummaryWriter : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun) { }

            public void RunFinished(ITestResultAdaptor result)
            {
                var failures = new List<string>();
                Collect(result, failures);
                var mode = (result.Test.TestMode & TestMode.PlayMode) != 0 && (result.Test.TestMode & TestMode.EditMode) == 0
                    ? TestMode.PlayMode.ToString()
                    : SessionState.GetString(ModeKey, TestMode.EditMode.ToString());
                var sb = new StringBuilder();
                sb.AppendLine($"FINISHED {DateTime.Now:O}");
                sb.AppendLine($"status={result.TestStatus} passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount} inconclusive={result.InconclusiveCount} duration={result.Duration:0.00}s");
                foreach (var assembly in Assemblies(result))
                    sb.AppendLine($"  {assembly.Name}: passed={assembly.PassCount} failed={assembly.FailCount} skipped={assembly.SkipCount}");
                foreach (var f in failures) sb.AppendLine(f);
                Directory.CreateDirectory(SummaryDir);
                File.WriteAllText(Path.Combine(SummaryDir, mode + ".txt"), sb.ToString());
                Debug.Log($"[tests] {mode}: passed={result.PassCount} failed={result.FailCount} skipped={result.SkipCount}");
            }

            public void TestStarted(ITestAdaptor test) { }

            public void TestFinished(ITestResultAdaptor result) { }

            /// <summary>Result nodes for test assemblies (names ending in .dll), found below the run root.</summary>
            private static IEnumerable<ITestResultAdaptor> Assemblies(ITestResultAdaptor r)
            {
                if (r.Name.EndsWith(".dll")) { yield return r; yield break; }
                if (!r.HasChildren) yield break;
                foreach (var c in r.Children)
                foreach (var a in Assemblies(c))
                    yield return a;
            }

            private static void Collect(ITestResultAdaptor r, List<string> failures)
            {
                if (!r.HasChildren)
                {
                    if (r.TestStatus == TestStatus.Failed) failures.Add($"FAIL {r.FullName}\n  {r.Message?.Trim()}\n  {FirstLines(r.StackTrace, 4)}");
                    return;
                }
                foreach (var c in r.Children) Collect(c, failures);
            }

            private static string FirstLines(string s, int n)
            {
                if (string.IsNullOrEmpty(s)) return "";
                var lines = s.Split('\n');
                return string.Join("\n  ", lines, 0, Math.Min(n, lines.Length)).Trim();
            }
        }
    }
}
