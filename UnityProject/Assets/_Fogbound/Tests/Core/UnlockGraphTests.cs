#nullable enable
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class UnlockGraphTests
    {
        private static CaseData Clockmaker => TestContent.LoadCase("c01_clockmaker");

        [TestCase("A")]
        [TestCase("B")]
        [TestCase("C")]
        public void Should_ReachEveryProof_When_UsingChipsOnly(string variant)
        {
            var c = Clockmaker;
            var reach = UnlockGraph.Reachable(c, variant);
            var proof = c.Variant(variant)!.Proof;
            var missing = proof.Where(p => !reach.Contains(p)).ToArray();
            CollectionAssert.IsEmpty(missing, $"variant {variant} unreachable proof");
        }

        [TestCase("A")]
        [TestCase("B")]
        [TestCase("C")]
        public void Should_ReachEveryRequiredFact_When_UsingChipsOnly(string variant)
        {
            var c = Clockmaker;
            var reach = UnlockGraph.Reachable(c, variant);
            foreach (var f in c.Facts.Where(f => f.Required.Contains(variant) && f.Variants.Contains(variant)))
                Assert.IsTrue(reach.Contains(f.Id), $"{variant}: {f.Id}");
        }

        [Test]
        public void Should_StartFromReportsAndHotspots_When_NothingElseIsKnown()
        {
            var c = Clockmaker;
            var reach = UnlockGraph.Reachable(c, "A");
            foreach (var r in c.Reports) Assert.IsTrue(reach.Contains(r), r);
            Assert.IsTrue(reach.Contains("d_time_faked"), "tutorial deduction reachable");
            Assert.AreEqual(reach.Known.Count, reach.Order.Count);
        }

        [Test]
        public void Should_ExcludeOtherVariantFacts_When_Reaching()
        {
            var c = Clockmaker;
            var onlyB = c.Facts.Where(f => !f.Variants.IsAll && f.Variants.Contains("B") && !f.Variants.Contains("A")).Select(f => f.Id).ToArray();
            Assume.That(onlyB, Is.Not.Empty);
            var reachA = UnlockGraph.Reachable(c, "A");
            foreach (var id in onlyB) Assert.IsFalse(reachA.Contains(id), id);
        }

        [Test]
        public void Should_HonourRequiresAndRequiresAny_When_GatingTopics()
        {
            var c = new CaseData
            {
                Id = "t",
                Reports = new[] { "f_a" },
                Facts = new[] { new FactData { Id = "f_a" }, new FactData { Id = "f_b" }, new FactData { Id = "f_c" }, new FactData { Id = "f_d" } },
                Topics = new[]
                {
                    new TopicData { Id = "t1", Requires = new[] { "f_a" }, Reveals = new PerVariantList(new[] { "f_b" }, null) },
                    new TopicData { Id = "t2", Requires = new[] { "f_a", "f_zzz" }, Reveals = new PerVariantList(new[] { "f_c" }, null) },
                    new TopicData { Id = "t3", RequiresAny = new[] { "f_zzz", "f_b" }, Reveals = new PerVariantList(new[] { "f_d" }, null) },
                },
                Variants = new[] { new VariantData { Id = "A" } },
            };
            var reach = UnlockGraph.Reachable(c, "A");
            Assert.IsTrue(reach.Contains("f_b"));
            Assert.IsFalse(reach.Contains("f_c"), "AND requirement not met");
            Assert.IsTrue(reach.Contains("f_d"), "OR requirement met through f_b");
        }

        [Test]
        public void Should_UnlockTopic_When_TriggerCardIsKnown()
        {
            var c = new CaseData
            {
                Id = "t",
                Reports = new[] { "f_card" },
                Facts = new[] { new FactData { Id = "f_card" }, new FactData { Id = "f_secret" }, new FactData { Id = "f_shown" } },
                Topics = new[] { new TopicData { Id = "t_locked", Requires = new[] { "f_never" }, Reveals = new PerVariantList(new[] { "f_secret" }, null) } },
                Triggers = new[] { new TriggerData { Id = "x", Card = "f_card", Reveals = new PerVariantList(new[] { "f_shown" }, null), UnlocksTopics = new[] { "t_locked" } } },
                Deductions = new[] { new DeductionData { Id = "d", Pair = new[] { "f_shown", "f_secret" } } },
                Variants = new[] { new VariantData { Id = "A" } },
            };
            var reach = UnlockGraph.Reachable(c, "A");
            CollectionAssert.IsSubsetOf(new[] { "f_shown", "f_secret", "d" }, reach.Known.ToArray());
        }
    }
}
