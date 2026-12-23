#nullable enable
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class BuildProfileTests
    {
        private static string Json(string channel, string commerce, string ai = "") =>
            $"{{\"schema\":1,\"channel\":\"{channel}\",\"commerceUrl\":\"{commerce}\",\"aiUrl\":\"{ai}\",\"build\":42}}";

        [TestCase(null)]
        [TestCase("")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{\"schema\":2,\"channel\":\"dev\"}")]
        [TestCase("{\"schema\":1,\"channel\":\"dev\",\"build\":\"x\"}")]
        public void Should_CloseTheShop_When_ProfileMissingOrBroken(string? json)
        {
            var p = BuildProfile.Parse(json);
            Assert.AreEqual(BuildChannel.Release, p.Channel);
            Assert.AreEqual(CommerceMode.Unavailable, p.Commerce(inEditor: false), "a player build never falls back to the scripted store");
            Assert.IsFalse(p.LiveAi);
        }

        // The defect found at 075c192: a device build without a proxy address sold through the mock store.
        [TestCase("release", "", CommerceMode.Unavailable)]
        [TestCase("internal", "", CommerceMode.Unavailable)]
        [TestCase("release", "http://pay.example.com", CommerceMode.Unavailable)]
        [TestCase("release", "https://localhost:8787", CommerceMode.Unavailable)]
        [TestCase("release", "https://REPLACE_WITH_DOMAIN", CommerceMode.Unavailable)]
        [TestCase("release", "not a url", CommerceMode.Unavailable)]
        [TestCase("release", "https://pay.example.com", CommerceMode.Live)]
        [TestCase("internal", "https://pay.example.com", CommerceMode.Live)]
        [TestCase("dev", "", CommerceMode.Scripted)]
        [TestCase("dev", "http://localhost:8787", CommerceMode.Live)]
        [TestCase("dev", "http://pay.example.com", CommerceMode.Unavailable)]
        public void Should_PickCommerceExplicitly_When_PlayerBuild(string channel, string url, CommerceMode expected)
        {
            Assert.AreEqual(expected, BuildProfile.Parse(Json(channel, url)).Commerce(inEditor: false));
        }

        [TestCase("https://example.com/privacy", "https://example.com/privacy")]
        [TestCase("http://example.com/privacy", "")]
        [TestCase("https://REPLACE_WITH_DOMAIN/privacy", "")]
        [TestCase("javascript:alert(1)", "")]
        public void Should_OnlyOfferRealLinks_When_ProfileNamesPages(string url, string expected)
        {
            var p = BuildProfile.Parse($"{{\"schema\":1,\"channel\":\"release\",\"privacyUrl\":\"{url}\"}}");
            Assert.AreEqual((expected, ""), (p.PrivacyUrl, p.SupportUrl));
        }

        [Test]
        public void Should_KeepCommerceOpen_When_LiveAiIsOff()
        {
            var p = BuildProfile.Parse(Json("release", "https://pay.example.com"));
            Assert.IsFalse(p.LiveAi);
            Assert.AreEqual(CommerceMode.Live, p.Commerce(false));
            Assert.AreEqual(CommerceMode.Scripted, p.Commerce(inEditor: true));
        }
    }
}
