#nullable enable
using System;
using System.Linq;
using System.Text;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class VariantsTests
    {
        private static readonly VariantData[] Abc =
        {
            new VariantData { Id = "A" }, new VariantData { Id = "B" }, new VariantData { Id = "C" },
        };

        [TestCase("", 0x811c9dc5u)]
        [TestCase("a", 0xe40c292cu)]
        [TestCase("foobar", 0xbf9cf968u)]
        public void Should_MatchReferenceVectors_When_HashingWithFnv1a(string input, uint expected)
        {
            Assert.AreEqual(expected, Variants.Fnv1a(input));
        }

        [Test]
        public void Should_BeStable_When_Assigning1000PlayerIds()
        {
            // Golden values computed independently in Python (see docs/reports/M0-report.md). If this fails,
            // existing players would silently switch culprit — never "fix" it by updating the constants.
            var seq = new StringBuilder();
            for (var i = 0; i < 1000; i++) seq.Append(Variants.Assign($"player-{i}", "c01_clockmaker", Abc).Id);
            var s = seq.ToString();

            StringAssert.StartsWith("ACAAAACCBBACAABBBACA", s);
            Assert.AreEqual(343, s.Count(ch => ch == 'A'));
            Assert.AreEqual(311, s.Count(ch => ch == 'B'));
            Assert.AreEqual(346, s.Count(ch => ch == 'C'));
            Assert.AreEqual(1036738586u, Variants.Fnv1a(s));
        }

        [Test]
        public void Should_ReturnSameVariant_When_CalledTwice()
        {
            for (var i = 0; i < 1000; i++)
                Assert.AreEqual(Variants.Assign($"id{i}", "c01", Abc).Id, Variants.Assign($"id{i}", "c01", Abc).Id);
        }

        [Test]
        public void Should_DependOnDateOnly_When_PickingDaily()
        {
            Assert.AreEqual(1, Variants.Daily(new DateTime(2026, 11, 20, 0, 0, 1, DateTimeKind.Utc), "m01", 3));
            Assert.AreEqual(1, Variants.Daily(new DateTime(2026, 11, 20, 23, 59, 59, DateTimeKind.Utc), "m01", 3));
            Assert.AreEqual(2, Variants.Daily(new DateTime(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc), "m01", 3));
        }

        [Test]
        public void Should_Throw_When_NoVariants()
        {
            Assert.Throws<ArgumentException>(() => Variants.Assign("p", "c", Array.Empty<VariantData>()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Variants.Daily(DateTime.UtcNow, "m", 0));
        }
    }
}
