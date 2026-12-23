#nullable enable
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Fogbound.Services
{
    /// <summary>
    /// Receipt checks against the commerce server (docs/release/COMMERCE_CONTRACT.md). Independent of the AI actor, its
    /// address, consent and quota. The store evidence is the credential, so the app carries no key and opens no session.
    /// </summary>
    public sealed class HttpEntitlementVerifier : IEntitlementVerifier
    {
        private const int TimeoutSeconds = 15;
        private readonly string _baseUrl;

        public HttpEntitlementVerifier(string baseUrl) => _baseUrl = baseUrl.TrimEnd('/');

        public async Task<Verification> Verify(string store, StoreOrder order, CancellationToken ct)
        {
            var (code, body) = await Post("/v1/commerce/verify", CommerceWire.VerifyRequest(store, order), ct);
            return CommerceWire.ParseVerification(code, body);
        }

        public async Task<IReadOnlyDictionary<string, RightState>?> Status(IReadOnlyList<string> entitlementIds, CancellationToken ct)
        {
            var (code, body) = await Post("/v1/commerce/status", CommerceWire.StatusRequest(entitlementIds), ct);
            return CommerceWire.ParseStatus(code, body);
        }

        private async Task<(long code, string body)> Post(string path, string json, CancellationToken ct)
        {
            using var req = new UnityWebRequest(_baseUrl + path, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds,
                // A redirect would send the receipt to an address nobody reviewed.
                redirectLimit = 0,
            };
            req.SetRequestHeader("Content-Type", "application/json");
            using (ct.Register(req.Abort))
                await req.SendWebRequest();
            ct.ThrowIfCancellationRequested();
            return (req.result == UnityWebRequest.Result.ConnectionError ? 0 : req.responseCode, req.downloadHandler?.text ?? "");
        }
    }
}
