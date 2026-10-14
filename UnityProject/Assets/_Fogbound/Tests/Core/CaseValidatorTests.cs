#nullable enable
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class CaseValidatorTests
    {
        private const string CaseId = "c01_clockmaker";

        private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>?> EnOnly() =>
            new Dictionary<string, IReadOnlyDictionary<string, string>?> { ["en"] = TestContent.StringTable("en", CaseId) };

        [Test]
        public void Should_HaveNoFailures_When_ValidatingClockmaker()
        {
            var findings = CaseValidator.Validate(TestContent.LoadCase(CaseId), EnOnly());
            var fails = findings.Where(f => f.Level == FindingLevel.Fail).ToArray();
            CollectionAssert.IsEmpty(fails, string.Join("\n", fails.Select(f => f.ToString())));
        }

        [Test]
        public void Should_MatchPythonWarnings_When_ValidatingClockmaker()
        {
            // tools/validate_cases.py reports one warning per placeholder hotspot and nothing else for EN.
            var c = TestContent.LoadCase(CaseId);
            var placeholders = c.Scenes.SelectMany(s => s.Hotspots).Count(h => h.Placeholder);
            var findings = CaseValidator.Validate(c, EnOnly());
            Assert.AreEqual(placeholders, CaseValidator.Count(findings, FindingLevel.Warn));
        }

        [Test]
        public void Should_Fail_When_ProofIsUnreachable()
        {
            var c = TestContent.LoadCase(CaseId);
            var broken = c with { Variants = c.Variants.Select(v => v.Id == "A" ? v with { Proof = v.Proof.Append("f_does_not_exist").ToArray() } : v).ToArray() };
            var findings = CaseValidator.Validate(broken);
            Assert.IsTrue(findings.Any(f => f.Level == FindingLevel.Fail && f.Message.Contains("c01_clockmaker/A: all proof reachable") && f.Message.Contains("f_does_not_exist")));
        }

        [Test]
        public void Should_Fail_When_DeductionIncriminatesInnocent()
        {
            var c = TestContent.LoadCase(CaseId);
            var broken = c with { Deductions = c.Deductions.Select(d => d.Id == "d_time_faked" ? d with { Suspect = "pymm" } : d).ToArray() };
            var findings = CaseValidator.Validate(broken);
            Assert.IsTrue(findings.Any(f => f.Level == FindingLevel.Fail && f.Message.Contains("incriminates an innocent")));
        }

        [Test]
        public void Should_Fail_When_TranslationLosesClueToken()
        {
            var c = TestContent.LoadCase(CaseId);
            var en = TestContent.StringTable("en", CaseId)!;
            var fact = c.Facts.First(f => !f.HasVariantCard && f.ClueTokens.Count > 0);
            var vi = en.ToDictionary(kv => kv.Key, kv => kv.Value);
            vi[StringKeys.FactCard(fact, "A")] = "—";
            var tables = new Dictionary<string, IReadOnlyDictionary<string, string>?> { ["en"] = en, ["vi"] = vi };
            var findings = CaseValidator.Validate(c, tables);
            Assert.IsTrue(findings.Any(f => f.Level == FindingLevel.Fail && f.Message.Contains("vi string") && f.Message.Contains("lost clue token")));
        }

        [Test]
        public void Should_FailForEnglishOnly_When_StringTableIsMissing()
        {
            var c = TestContent.LoadCase(CaseId);
            var tables = new Dictionary<string, IReadOnlyDictionary<string, string>?> { ["en"] = null, ["vi"] = null };
            var findings = CaseValidator.Validate(c, tables);
            Assert.IsTrue(findings.Any(f => f.Level == FindingLevel.Fail && f.Message.Contains("no en string table")));
            Assert.IsTrue(findings.Any(f => f.Level == FindingLevel.Warn && f.Message.Contains("no vi string table")));
        }

        [Test]
        public void Should_Fail_When_IdsAreDuplicated()
        {
            var c = TestContent.LoadCase(CaseId);
            var broken = c with { Facts = c.Facts.Append(c.Facts[0]).ToArray() };
            Assert.IsTrue(CaseValidator.Validate(broken).Any(f => f.Level == FindingLevel.Fail && f.Message.Contains("fact ids unique")));
        }
    }
}
