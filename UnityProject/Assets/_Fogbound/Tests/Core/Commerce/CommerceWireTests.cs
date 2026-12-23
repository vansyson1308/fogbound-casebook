#nullable enable
using System.Linq;
using Fogbound.Core;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class CommerceWireTests
    {
        [Test]
        public void Should_CarryTheStoreEvidenceOnly_When_AskingToVerify()
        {
            var o = JObject.Parse(CommerceWire.VerifyRequest("apple", new StoreOrder("pack1_lamplighter", "123", "r", "j")));
            CollectionAssert.AreEquivalent(new[] { "store", "productId", "transactionId", "receipt", "jws" }, o.Properties().Select(p => p.Name));
            Assert.IsNull(JObject.Parse(CommerceWire.VerifyRequest("google", new StoreOrder("p", "1")))["jws"]);
            Assert.AreEqual(10, ((JArray)JObject.Parse(CommerceWire.StatusRequest(Enumerable.Range(0, 40).Select(i => "e" + i).ToArray()))["entitlementIds"]!).Count);
        }

        [TestCase(200, "{\"state\":\"owned\",\"productId\":\"p\",\"entitlementId\":\"e\",\"environment\":\"sandbox\"}", VerifyState.Owned)]
        [TestCase(200, "{\"state\":\"pending\"}", VerifyState.Pending)]
        [TestCase(200, "{\"state\":\"revoked\",\"entitlementId\":\"e\"}", VerifyState.Revoked)]
        [TestCase(200, "{\"state\":\"rejected\",\"reason\":\"wrong_bundle\"}", VerifyState.Rejected)]
        [TestCase(503, "{\"state\":\"retry\",\"reason\":\"not_configured\",\"retryAfterSec\":60}", VerifyState.Retry)]
        [TestCase(0, "", VerifyState.Retry)]
        [TestCase(200, "<html>Welcome to Hotel Wi-Fi</html>", VerifyState.Retry)]
        [TestCase(200, "{\"valid\":true}", VerifyState.Retry)]
        [TestCase(200, "{\"state\":[\"owned\"]}", VerifyState.Retry)]
        [TestCase(500, "{\"state\":\"owned\",\"productId\":\"p\",\"entitlementId\":\"e\"}", VerifyState.Retry)]
        [TestCase(400, "{\"state\":\"revoked\"}", VerifyState.Retry)]
        public void Should_OnlyBelieveAClearAnswer_When_ParsingVerification(long code, string body, VerifyState expected)
        {
            Assert.AreEqual(expected, CommerceWire.ParseVerification(code, body).State);
        }

        [Test]
        public void Should_KeepReasonAndPause_When_ServerAsksToWait()
        {
            var v = CommerceWire.ParseVerification(503, "{\"state\":\"retry\",\"reason\":\"not_configured\",\"retryAfterSec\":60}");
            Assert.AreEqual(("not_configured", 60), (v.Reason, v.RetryAfterSec));
        }

        [Test]
        public void Should_TreatOnlyExplicitRevocationAsRevoked_When_ParsingStatus()
        {
            var map = CommerceWire.ParseStatus(200, "{\"items\":[{\"entitlementId\":\"a\",\"state\":\"owned\"},{\"entitlementId\":\"b\",\"state\":\"revoked\"},{\"entitlementId\":\"c\",\"state\":\"x\"},{\"state\":\"revoked\"}]}")!;
            Assert.AreEqual((RightState.Owned, RightState.Revoked, RightState.Unknown, 3), (map["a"], map["b"], map["c"], map.Count));
            Assert.IsNull(CommerceWire.ParseStatus(503, "{\"items\":[]}"));
            Assert.IsNull(CommerceWire.ParseStatus(200, "nope"));
        }
    }
}
