#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// The JSON of docs/release/COMMERCE_CONTRACT.md. Anything the game does not recognise reads as "try again later":
    /// a captive portal, a half answer or a future state must never grant, reject or revoke a right.
    /// </summary>
    public static class CommerceWire
    {
        /// <summary>The server accepts at most this many ids per status call.</summary>
        public const int MaxStatusIds = 10;

        public static string VerifyRequest(string store, StoreOrder order)
        {
            var o = new JObject
            {
                ["store"] = store, ["productId"] = order.ProductId, ["transactionId"] = order.TransactionId, ["receipt"] = order.Receipt,
            };
            if (!string.IsNullOrEmpty(order.Jws)) o["jws"] = order.Jws;
            return o.ToString(Formatting.None);
        }

        public static string StatusRequest(IReadOnlyList<string> entitlementIds) =>
            new JObject { ["entitlementIds"] = new JArray(entitlementIds.Take(MaxStatusIds).Cast<object>().ToArray()) }.ToString(Formatting.None);

        public static Verification ParseVerification(long httpCode, string body)
        {
            if (httpCode == 0) return Verification.RetryLater("network");
            if (!(Parse(body) is { } o)) return Verification.RetryLater($"http_{httpCode}");
            var reason = Text(o, "reason");
            if (httpCode != 200) return Verification.RetryLater(reason.Length > 0 ? reason : $"http_{httpCode}", Number(o, "retryAfterSec"));
            VerifyState? state = Text(o, "state") switch
            {
                "owned" => VerifyState.Owned,
                "pending" => VerifyState.Pending,
                "revoked" => VerifyState.Revoked,
                "rejected" => VerifyState.Rejected,
                _ => null,
            };
            return state is { } s
                ? new Verification(s, Text(o, "productId"), Text(o, "entitlementId"), Text(o, "environment"), reason)
                : Verification.RetryLater(reason.Length > 0 ? reason : "bad_answer", Number(o, "retryAfterSec"));
        }

        /// <summary>Null when the server did not give a usable answer.</summary>
        public static IReadOnlyDictionary<string, RightState>? ParseStatus(long httpCode, string body)
        {
            if (httpCode != 200 || !(Parse(body)?["items"] is JArray items)) return null;
            var map = new Dictionary<string, RightState>();
            foreach (var item in items.OfType<JObject>())
            {
                var id = Text(item, "entitlementId");
                if (id.Length == 0) continue;
                map[id] = Text(item, "state") switch { "owned" => RightState.Owned, "revoked" => RightState.Revoked, _ => RightState.Unknown };
            }
            return map;
        }

        private static JObject? Parse(string body)
        {
            try
            {
                return JObject.Parse(body);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string Text(JObject o, string key) => o[key] is JValue { Type: JTokenType.String } v ? (string)v! : "";

        private static int Number(JObject o, string key) => o[key] is JValue { Type: JTokenType.Integer } v ? (int)Math.Max(0, Math.Min(86400, (long)v)) : 0;
    }
}
