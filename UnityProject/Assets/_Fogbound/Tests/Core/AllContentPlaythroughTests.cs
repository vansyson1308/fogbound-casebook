#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>
    /// Non-negotiable #2 for every shipped story case and Morning Edition mini: each variant reaches a correct
    /// accusation with chips, scene and Board alone (no free text, no AI), and the engine's validator agrees.
    /// </summary>
    public class AllContentPlaythroughTests
    {
        public static IEnumerable<TestCaseData> Variants()
        {
            var root = TestContent.RepoRoot;
            var files = Directory.GetFiles(Path.Combine(root, "content", "cases"), "*.json")
                .Concat(Directory.Exists(Path.Combine(root, "content", "minis")) ? Directory.GetFiles(Path.Combine(root, "content", "minis"), "*.json") : new string[0])
                .OrderBy(f => f);
            foreach (var file in files)
            {
                var c = CaseLoader.FromJson(File.ReadAllText(file));
                foreach (var v in c.Variants)
                    yield return new TestCaseData(file, v.Id).SetName($"Should_SolveWithChipsOnly_When_Playing({c.Id},{v.Id})");
            }
        }

        [TestCaseSource(nameof(Variants))]
        public void Should_SolveWithChipsOnly_When_Playing(string file, string variant)
        {
            var c = CaseLoader.FromJson(File.ReadAllText(file));
            var v = c.Variant(variant)!;
            var session = CaseSession.Start(c, variant);

            Play.Execute(session, SolutionPlanner.Plan(c, variant, v.Proof));
            foreach (var p in v.Proof) Assert.IsTrue(session.State.Knows(p), $"{c.Id}/{variant}: proof {p} reached");

            var result = session.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]);
            Assert.IsTrue(result.Ok, result.Error.ToString());
            Assert.IsTrue(result.Correct, $"{c.Id}/{variant}");
            Assert.AreEqual(CaseStatus.Solved, session.State.Status);
            if (c.Daily) Assert.LessOrEqual(session.State.Questions, c.Par, $"{c.Id}/{variant}: the planned route fits par");
        }

        [TestCaseSource(nameof(Variants))]
        public void Should_PassEngineValidator_When_Loaded(string file, string variant)
        {
            var c = CaseLoader.FromJson(File.ReadAllText(file));
            var failures = CaseValidator.Validate(c).Where(f => f.Level == FindingLevel.Fail).Select(f => f.Message).ToArray();
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
