#nullable enable
using System.Collections.Generic;
using Fogbound.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class SaveTests
    {
        // The example from GDD §17.3 plus the v2 additions (attempts, pressure).
        private const string GddExample = @"{ ""v"": 1,
  ""cases"": { ""c01_clockmaker"": { ""variant"": ""B"", ""cards"": [""f_tod_window""], ""questions"": 14,
             ""patience"": {""lottie"": 5}, ""pressure"": {""lottie"": 2}, ""attempts"": 1, ""teaUsed"": false, ""hints"": 1,
             ""solved"": true, ""score"": 86, ""rank"": ""inspector"", ""variantsSolved"": [""B""] } },
  ""daily"": { ""lastDate"": ""2026-11-20"", ""streak"": 5, ""history"": {""2026-11-20"": {""score"": 92, ""q"": 9}} },
  ""xp"": 340, ""shillings"": 120, ""hintsOwned"": 3, ""decor"": {""desk"": ""oak""}, ""outfits"": [""scarf""],
  ""inkwellsFound"": [""c01_shop""], ""settings"": {""textSize"": ""M"", ""reduceMotion"": false, ""lang"": ""en""} }";

        [Test]
        public void Should_BeIdentity_When_MigratingV1ToV1()
        {
            var upgraded = SaveMigrations.Upgrade(GddExample);
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(GddExample), JObject.Parse(upgraded)));
        }

        [Test]
        public void Should_StampVersion_When_SaveHasNoVersion()
        {
            var upgraded = JObject.Parse(SaveMigrations.Upgrade(@"{""xp"": 5}"));
            Assert.AreEqual(SaveMigrations.CurrentVersion, upgraded.Value<int>("v"));
            Assert.AreEqual(5, upgraded.Value<int>("xp"));
        }

        [Test]
        public void Should_NotMutateInput_When_Migrating()
        {
            const string input = @"{""xp"": 5}";
            SaveMigrations.Upgrade(input);
            Assert.AreEqual(@"{""xp"": 5}", input);
        }

        [Test]
        public void Should_Throw_When_SaveIsFromTheFuture()
        {
            Assert.Throws<SaveFormatException>(() => SaveMigrations.Upgrade(@"{""v"": 99}"));
        }

        [Test]
        public void Should_Throw_When_SaveIsGarbage()
        {
            Assert.Throws<SaveFormatException>(() => SaveCodec.FromJson("not json"));
        }

        [Test]
        public void Should_ReadEveryField_When_ParsingGddExample()
        {
            var save = SaveCodec.FromJson(GddExample);
            var c01 = save.Cases["c01_clockmaker"];
            Assert.AreEqual("B", c01.Variant);
            Assert.AreEqual(14, c01.Questions);
            Assert.AreEqual(2, c01.Pressure["lottie"]);
            Assert.AreEqual(1, c01.Attempts);
            Assert.AreEqual(92, save.Daily.History["2026-11-20"].Score);
            Assert.AreEqual("oak", save.Decor["desk"]);
            Assert.AreEqual("M", save.Settings.TextSize);
            Assert.IsTrue(save.Settings.Hunches, "missing optional setting gets its default");
        }

        [Test]
        public void Should_RoundTrip_When_EncodingAndDecoding()
        {
            var save = SaveCodec.FromJson(GddExample) with { Xp = 999, Settings = new SettingsData { TextSize = TextSizes.Large, Lang = "vi" } };
            var json = SaveCodec.ToJson(save);
            var back = SaveCodec.FromJson(json);
            Assert.AreEqual(json, SaveCodec.ToJson(back));
            Assert.AreEqual(999, back.Xp);
            Assert.AreEqual("vi", back.Settings.Lang);
            StringAssert.Contains("\"c01_clockmaker\"", json, "dictionary keys are not camel-cased");
            StringAssert.Contains("\"2026-11-20\"", json);
        }

        [Test]
        public void Should_HaveDefaults_When_New()
        {
            var save = SaveData.New();
            Assert.AreEqual(SaveMigrations.CurrentVersion, save.V);
            Assert.AreEqual("en", save.Settings.Lang);
            Assert.AreEqual(0, save.Cases.Count);
        }
    }
}
