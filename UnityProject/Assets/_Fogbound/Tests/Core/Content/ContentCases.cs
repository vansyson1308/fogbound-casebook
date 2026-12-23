#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>Every shipped case and mini, loaded once and shared (the records are immutable).</summary>
    internal static class ContentCases
    {
        private static IReadOnlyList<CaseData>? _all;

        public static IReadOnlyList<CaseData> All => _all ??= new[] { "cases", "minis" }
            .SelectMany(dir => Directory.GetFiles(Path.Combine(TestContent.RepoRoot, "content", dir), "*.json"))
            .OrderBy(f => f, System.StringComparer.Ordinal)
            .Select(f => CaseLoader.FromJson(File.ReadAllText(f)))
            .ToArray();

        public static CaseData Get(string id) => All.First(c => c.Id == id);

        /// <summary>One test per case and variant.</summary>
        public static IEnumerable<TestCaseData> Variants() =>
            All.SelectMany(c => c.Variants.Select(v => new TestCaseData(c.Id, v.Id)));

        /// <summary>One test per case, variant and language.</summary>
        public static IEnumerable<TestCaseData> Paths() =>
            All.SelectMany(c => c.Variants.SelectMany(v => new[] { "en", "vi" }.Select(l => new TestCaseData(c.Id, v.Id, l))));

        /// <summary>Makes every deduction the known cards allow, until nothing new appears.</summary>
        public static void LinkAll(CaseSession s)
        {
            while (HintEngine.MakeableDeductions(s.Case, s.State).FirstOrDefault() is { } d)
                Assert.IsTrue(s.Link(d.Pair[0], d.Pair[1]).Made, $"{s.Case.Id}: {d.Id}");
        }
    }
}
