#nullable enable
using System;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class SettingsRulesTests
    {
        [TestCase(SettingsRules.TextSize, "L")]
        [TestCase(SettingsRules.ReduceMotion, "on")]
        [TestCase(SettingsRules.Hunches, "off")]
        [TestCase(SettingsRules.AccessibleFont, "on")]
        [TestCase(SettingsRules.Lang, "vi")]
        public void Should_ReportNewValue_When_ChoiceApplied(string group, string value)
        {
            var s = SettingsRules.Apply(new SettingsData(), group, value);
            Assert.AreEqual(value, SettingsRules.Selected(s, group));
        }

        [Test]
        public void Should_NotMutateOriginal_When_Applying()
        {
            var original = new SettingsData();
            SettingsRules.Apply(original, SettingsRules.TextSize, "S");
            Assert.AreEqual("M", original.TextSize);
        }

        [TestCase(SettingsRules.TextSize, "XL")]
        [TestCase(SettingsRules.Lang, "fr")]
        [TestCase(SettingsRules.Hunches, "maybe")]
        [TestCase("volume", "on")]
        public void Should_Throw_When_ChoiceIsUnknown(string group, string value)
        {
            Assert.Throws<ArgumentException>(() => SettingsRules.Apply(new SettingsData(), group, value));
        }

        [Test]
        public void Should_GrowText_When_SizeIncreases()
        {
            Assert.Less(SettingsRules.Scale("S"), SettingsRules.Scale("M"));
            Assert.Less(SettingsRules.Scale("M"), SettingsRules.Scale("L"));
            Assert.AreEqual(1f, SettingsRules.Scale("??"));
        }
    }
}
