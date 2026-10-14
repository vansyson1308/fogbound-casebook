#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Fogbound.Core;
using Newtonsoft.Json;

namespace Fogbound.Tests.Core
{
    /// <summary>Finds the repo root (the folder holding content/cases) from Unity or from `dotnet test`.</summary>
    internal static class TestContent
    {
        private static string? _root;

        public static string RepoRoot => _root ??= FindRoot();

        public static string CasePath(string caseId) => Path.Combine(RepoRoot, "content", "cases", caseId + ".json");

        public static string ReadCaseJson(string caseId) => File.ReadAllText(CasePath(caseId));

        public static CaseData LoadCase(string caseId) => CaseLoader.FromJson(ReadCaseJson(caseId));

        public static IReadOnlyDictionary<string, string>? StringTable(string lang, string caseId)
        {
            var path = Path.Combine(RepoRoot, "content", "strings", lang, caseId + ".json");
            return File.Exists(path) ? JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path)) : null;
        }

        private static string FindRoot()
        {
            foreach (var start in new[] { Environment.CurrentDirectory, AppDomain.CurrentDomain.BaseDirectory })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    if (Directory.Exists(Path.Combine(dir.FullName, "content", "cases"))) return dir.FullName;
                    dir = dir.Parent;
                }
            }
            throw new DirectoryNotFoundException("Could not find the repo root (content/cases) above " + Environment.CurrentDirectory);
        }
    }
}
