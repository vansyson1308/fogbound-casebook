using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Fogbound.Core;
using Newtonsoft.Json;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace Fogbound.EditorTools
{
    /// <summary>Fogbound/Validate Cases (same checks as tools/validate_cases.py, through Core) and Fogbound/Sync Content.</summary>
    public static class ContentMenu
    {
        public sealed class ValidationRun
        {
            public int Files;
            public int Fails;
            public int Warns;
            public readonly List<string> Lines = new List<string>();
        }

        [MenuItem("Fogbound/Validate Cases", priority = 1)]
        public static void ValidateMenu()
        {
            var run = ValidateAll();
            var report = string.Join("\n", run.Lines) + $"\n\n{run.Files} file(s): {run.Fails} failure(s), {run.Warns} warning(s)";
            if (run.Fails > 0) Debug.LogError("[validator] FAILED\n" + report);
            else Debug.Log("[validator] green\n" + report);
        }

        /// <summary>Validates content/cases/*.json and content/minis/*.json with the string tables in content/strings.</summary>
        public static ValidationRun ValidateAll()
        {
            var run = new ValidationRun();
            var files = Glob(Path.Combine(EditorPaths.Content, "cases")).Concat(Glob(Path.Combine(EditorPaths.Content, "minis"))).ToArray();
            var stringsDir = Path.Combine(EditorPaths.Content, "strings");
            var langs = Directory.Exists(stringsDir) ? Directory.GetDirectories(stringsDir).Select(Path.GetFileName).OrderBy(l => l, StringComparer.Ordinal).ToArray() : new string[0];
            foreach (var path in files)
            {
                run.Files++;
                CaseData c;
                try
                {
                    c = CaseLoader.FromJson(File.ReadAllText(path));
                }
                catch (CaseLoadException e)
                {
                    run.Fails++;
                    run.Lines.Add($"[FAIL] {Path.GetFileName(path)}: {e.Message}");
                    continue;
                }
                var tables = langs.ToDictionary(l => l, l => LoadTable(Path.Combine(stringsDir, l, c.Id + ".json")));
                foreach (var f in CaseValidator.Validate(c, tables))
                {
                    if (f.Level == FindingLevel.Fail) run.Fails++;
                    if (f.Level == FindingLevel.Warn) run.Warns++;
                    if (f.Level != FindingLevel.Ok) run.Lines.Add(f.ToString());
                }
            }
            return run;
        }

        private static IEnumerable<string> Glob(string dir) =>
            Directory.Exists(dir) ? Directory.GetFiles(dir, "*.json").OrderBy(p => p, StringComparer.Ordinal) : Enumerable.Empty<string>();

        private static IReadOnlyDictionary<string, string> LoadTable(string path) =>
            File.Exists(path) ? JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path)) : null;

        [MenuItem("Fogbound/Sync Content", priority = 2)]
        public static void SyncMenu()
        {
            var (code, output) = RunPython(Path.Combine("tools", "sync_content.py"));
            if (code == 0)
            {
                Debug.Log("[sync] " + output);
                AssetDatabase.Refresh();
            }
            else Debug.LogError($"[sync] exit {code}\n{output}");
        }

        /// <summary>Runs a repo script with the first Python found on PATH. Returns exit code and combined output.</summary>
        public static (int code, string output) RunPython(string scriptRelativePath, string args = "")
        {
            foreach (var exe in new[] { "python", "python3", "py" })
            {
                try
                {
                    var psi = new ProcessStartInfo(exe, $"\"{scriptRelativePath}\" {args}")
                    {
                        WorkingDirectory = EditorPaths.RepoRoot,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8,
                    };
                    psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
                    using var p = Process.Start(psi);
                    var stdout = p.StandardOutput.ReadToEnd();
                    var stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    return (p.ExitCode, (stdout + stderr).Trim());
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    // Not on PATH — try the next name.
                }
            }
            return (-1, "Python not found on PATH (tried python, python3, py).");
        }
    }
}
