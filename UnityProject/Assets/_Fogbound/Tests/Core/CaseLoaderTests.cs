#nullable enable
using System.Linq;
using Fogbound.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class CaseLoaderTests
    {
        private const string CaseId = "c01_clockmaker";

        [Test]
        public void Should_LoadEveryCollection_When_ParsingClockmaker()
        {
            var json = JObject.Parse(TestContent.ReadCaseJson(CaseId));
            var c = TestContent.LoadCase(CaseId);

            Assert.AreEqual(CaseId, c.Id);
            Assert.AreEqual(2, c.Schema);
            Assert.AreEqual(((JArray)json["facts"]!).Count, c.Facts.Count);
            Assert.AreEqual(((JArray)json["topics"]!).Count, c.Topics.Count);
            Assert.AreEqual(((JArray)json["triggers"]!).Count, c.Triggers.Count);
            Assert.AreEqual(((JArray)json["deductions"]!).Count, c.Deductions.Count);
            Assert.AreEqual(((JArray)json["suspects"]!).Count, c.Suspects.Count);
            Assert.AreEqual(((JArray)json["scenes"]!).Count, c.Scenes.Count);
            Assert.AreEqual(((JArray)json["tutorialBeats"]!).Count, c.TutorialBeats.Count);
            CollectionAssert.AreEqual(new[] { "A", "B", "C" }, c.Variants.Select(v => v.Id).ToArray());
            Assert.AreEqual(3, c.MaxAttempts);
            Assert.IsTrue(c.Tutorial);
            Assert.IsNotEmpty(c.Public.Briefing);
            CollectionAssert.AreEquivalent(new[] { "A", "B", "C" }, c.Reveal.Keys.ToArray());
        }

        [Test]
        public void Should_MatchJsonIds_When_RoundTrippingEveryEntity()
        {
            var json = JObject.Parse(TestContent.ReadCaseJson(CaseId));
            var c = TestContent.LoadCase(CaseId);

            CollectionAssert.AreEqual(json["facts"]!.Select(f => (string)f["id"]!).ToArray(), c.Facts.Select(f => f.Id).ToArray());
            CollectionAssert.AreEqual(json["topics"]!.Select(f => (string)f["id"]!).ToArray(), c.Topics.Select(f => f.Id).ToArray());
            CollectionAssert.AreEqual(json["deductions"]!.Select(f => (string)f["id"]!).ToArray(), c.Deductions.Select(f => f.Id).ToArray());
            foreach (var d in c.Deductions) Assert.AreEqual(2, d.Pair.Count, d.Id);
        }

        [Test]
        public void Should_ResolvePerVariantForms_When_FieldsDifferByVariant()
        {
            var c = TestContent.LoadCase(CaseId);

            var smudge = c.Fact("f_clock_smudge")!;
            StringAssert.Contains("snuff", smudge.CardFor("A"));
            StringAssert.Contains("beeswax", smudge.CardFor("B"));
            CollectionAssert.AreEqual(new[] { "snuff|thuốc hít" }, smudge.TokensFor("A").ToArray(), "EN token with its VI alternative");
            Assert.AreEqual("ev_c01_smudge_tallow", smudge.IconFor("C"));
            Assert.IsTrue(smudge.Required.Contains("A"));

            var alibi = c.Topic("t_lottie_alibi")!;
            CollectionAssert.AreEqual(new[] { "f_lottie_alibi", "f_lottie_heard_man" }, alibi.Reveals.For("A").ToArray());
            CollectionAssert.AreEqual(new[] { "f_lottie_alibi" }, alibi.Reveals.For("B").ToArray());

            var harrow = c.Topic("t_lottie_harrow")!;
            Assert.IsNotNull(PerVariant.Get(harrow.Answer, "B"), "'all' answer applies to every variant");

            var cab = c.Triggers.First(t => t.Id == "x_crane_cab");
            Assert.IsTrue(cab.Variants.Contains("A"));
            Assert.IsFalse(cab.Variants.Contains("B"));
            Assert.AreEqual(1, cab.Pressure);

            Assert.IsNull(c.Deduction("d_time_faked")!.Suspect);
            Assert.AreEqual("crane", c.Deduction("d_crane_alibi_false")!.Suspect);
        }

        [Test]
        public void Should_StripAuthorMarks_When_BuildingModelCoverStory()
        {
            var c = TestContent.LoadCase(CaseId);
            foreach (var s in c.Suspects)
            {
                foreach (var kv in s.CoverStoryForModel)
                {
                    StringAssert.DoesNotStartWith("TRUE:", kv.Value, $"{s.Id}/{kv.Key}");
                    StringAssert.DoesNotStartWith("LIE:", kv.Value, $"{s.Id}/{kv.Key}");
                    StringAssert.DoesNotContain("In truth", kv.Value, $"{s.Id}/{kv.Key}");
                }
            }
            var lottie = c.Suspect("lottie")!;
            StringAssert.StartsWith("LIE:", lottie.CoverStoryAuthor["B"], "author text kept raw");
            StringAssert.Contains("In truth", lottie.CoverStoryAuthor["B"]);
        }

        [TestCase("TRUE: Home by ten.", "Home by ten.")]
        [TestCase("LIE: Slept all night. (In truth you poured the laudanum.)", "Slept all night.")]
        [TestCase("  lie:   Asleep.  ", "Asleep.")]
        [TestCase("No marks at all.", "No marks at all.")]
        public void Should_RemovePrefixAndTruthNote_When_Stripping(string raw, string expected)
        {
            Assert.AreEqual(expected, CaseLoader.StripAuthorMarks(raw));
        }

        [Test]
        public void Should_IgnoreUnknownFields_When_Loading()
        {
            var json = JObject.Parse(TestContent.ReadCaseJson(CaseId));
            json["somethingNew"] = new JObject { ["x"] = 1 };
            ((JObject)json["facts"]![0]!)["futureField"] = "ignored";
            var c = CaseLoader.FromJson(json.ToString());
            Assert.AreEqual(CaseId, c.Id);
        }

        [TestCase("")]
        [TestCase("{ not json")]
        [TestCase("{\"id\":\"x\",\"variants\":[]}")]
        [TestCase("{\"variants\":[{\"id\":\"A\"}]}")]
        public void Should_ThrowCaseLoadException_When_JsonIsInvalid(string json)
        {
            Assert.Throws<CaseLoadException>(() => CaseLoader.FromJson(json));
        }
    }
}
