using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class JourneyTests
    {
        private static readonly string[] Free = { "c01", "c02", "c03" };

        private static SaveData With(params (string id, CaseProgress p)[] cases) => SaveData.New() with { Cases = cases.ToDictionary(c => c.id, c => c.p) };

        private static readonly CaseProgress Solved = new CaseProgress { Variant = "A", VariantsSolved = new[] { "A" } };
        private static readonly CaseProgress Open = new CaseProgress { Variant = "A", Cards = new[] { "x" } };

        [Test]
        public void Should_OpenFirstCase_When_SaveIsNew()
        {
            Assert.AreEqual("c01", Journey.Next(Free, SaveData.New()));
            Assert.IsFalse(Journey.ArcComplete(Free, SaveData.New()));
        }

        [Test]
        public void Should_SkipClosedCases_When_LookingForTheNext()
        {
            Assert.AreEqual("c03", Journey.Next(Free, With(("c01", Solved), ("c02", Solved), ("c03", Open))));
        }

        [Test]
        public void Should_CountALostCaseAsClosed_When_AttemptsRanOut()
        {
            var lost = Open with { Status = CaseProgressMapper.StatusName(CaseStatus.Unsolved) };
            Assert.IsTrue(Journey.Closed(With(("c01", lost)), "c01"));
        }

        [Test]
        public void Should_CompleteTheArc_When_EveryFreeCaseHasAVerdict()
        {
            var save = With(("c01", Solved), ("c02", Solved), ("c03", Solved));
            Assert.IsTrue(Journey.ArcComplete(Free, save));
            Assert.IsNull(Journey.Next(Free, save));
            Assert.IsFalse(Journey.ArcComplete(new string[0], save), "no cases is not a finished arc");
        }

        [Test]
        public void Should_StayClosed_When_SolvedCaseIsReplayed()
        {
            Assert.IsTrue(Journey.Closed(With(("c01", Open with { VariantsSolved = new[] { "A" } })), "c01"));
        }
    }
}
