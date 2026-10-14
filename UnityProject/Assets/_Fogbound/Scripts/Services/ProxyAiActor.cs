#nullable enable
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using UnityEngine;
using UnityEngine.Networking;

namespace Fogbound.Services
{
    /// <summary>
    /// The live actor: POST /v1/turn on the Fogbound proxy (Cloudflare Worker), which holds the model keys and pins the
    /// model. Short-lived bearer tokens from /v1/session; 12 s timeout; one retry on 429/5xx; a proxy fallback reply
    /// (source = fallback) is surfaced as <see cref="ActorUnavailableException"/> so the player is not charged.
    /// </summary>
    public sealed class ProxyAiActor : IAiActor, IRemoteActor, ITranscriber, IReceiptVerifier
    {
        public const int TimeoutSeconds = 12;
        private const int RetryDelayMs = 600;

        private static readonly JsonSerializerSettings Json = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() },
            NullValueHandling = NullValueHandling.Ignore,
        };

        private readonly string _baseUrl;
        private readonly string _deviceId;
        private readonly string _devToken;
        private readonly string _sessionId = Guid.NewGuid().ToString("N");
        private readonly Func<string> _modelClass;
        private string? _token;
        private long _tokenExpiresMs;

        public ProxyAiActor(string baseUrl, string deviceId, string devToken = "", Func<string>? modelClass = null)
        {
            _modelClass = modelClass ?? (() => RemoteKeys.AiModelClassDefault);
            _baseUrl = (baseUrl ?? "").TrimEnd('/');
            _deviceId = deviceId;
            _devToken = devToken ?? "";
        }

        public bool Enabled => _baseUrl.Length > 0;

        public async Task<SuspectReply> Ask(SuspectAsk req, CancellationToken ct)
        {
            if (!Enabled) throw new ActorUnavailableException("disabled");
            var body = JObject.FromObject(req, JsonSerializer.Create(Json));
            body["sessionId"] = _sessionId;
            body["modelClass"] = _modelClass();
            for (var attempt = 0; ; attempt++)
            {
                await EnsureToken(ct);
                var (code, text) = await Post("/v1/turn", body.ToString(Formatting.None), _token, ct);
                if (code == 200) return Parse(text);
                if (code == 401 && attempt == 0)
                {
                    _token = null;
                    continue;
                }
                if ((code == 429 || code >= 500) && attempt == 0)
                {
                    await Task.Delay(RetryDelayMs, ct);
                    continue;
                }
                throw new ActorUnavailableException(code == 0 ? "network" : $"http_{code}");
            }
        }

        public async Task Report(ReplyReport report, CancellationToken ct)
        {
            if (!Enabled) return;
            await EnsureToken(ct);
            var body = JObject.FromObject(report, JsonSerializer.Create(Json));
            body["sessionId"] = _sessionId;
            var (code, _) = await Post("/v1/report", body.ToString(Formatting.None), _token, ct);
            if (code != 200) Debug.LogWarning($"[ai] report failed: {code}");
        }

        public async Task<int> DeleteMyData(CancellationToken ct)
        {
            if (!Enabled) return 0;
            await EnsureToken(ct);
            var (code, text) = await Post("/v1/delete", "{}", _token, ct);
            if (code != 200) throw new ActorUnavailableException(code == 0 ? "network" : $"delete_{code}");
            return (int?)JObject.Parse(text)["removed"] ?? 0;
        }

        /// <summary>Server-side receipt check; false keeps the order pending (the store re-delivers it).</summary>
        public async Task<bool> Verify(string store, string productId, string receipt, string transactionId, CancellationToken ct)
        {
            if (!Enabled) return false;
            await EnsureToken(ct);
            var body = new JObject { ["store"] = store, ["productId"] = productId, ["receipt"] = receipt, ["transactionId"] = transactionId };
            var (code, text) = await Post("/v1/iap/verify", body.ToString(Formatting.None), _token, ct);
            if (code != 200) return false;
            return (bool?)JObject.Parse(text)["valid"] ?? false;
        }

        /// <summary>Cloud STT fallback: one WAV → /v1/stt → transcript.</summary>
        public async Task<string> Transcribe(byte[] wav, string locale, CancellationToken ct)
        {
            if (!Enabled) throw new ActorUnavailableException("disabled");
            await EnsureToken(ct);
            var (code, text) = await Post("/v1/stt?lang=" + UnityWebRequest.EscapeURL(locale), wav, "audio/wav", _token, ct);
            if (code != 200) throw new ActorUnavailableException(code == 0 ? "network" : $"stt_{code}");
            return (string?)JObject.Parse(text)["text"] ?? "";
        }

        /// <summary>Proxy response → reply; a proxy fallback (source = fallback) becomes ActorUnavailableException.</summary>
        public static SuspectReply Parse(string text)
        {
            JObject o;
            try
            {
                o = JObject.Parse(text);
            }
            catch (JsonException e)
            {
                throw new ActorUnavailableException("bad_json", e);
            }
            if ((string?)o["source"] == "fallback") throw new ActorUnavailableException((string?)o["reason"] ?? "fallback");
            return new SuspectReply
            {
                Reply = (string?)o["reply"] ?? "",
                Facts = o["facts"]?.ToObject<string[]>() ?? Array.Empty<string>(),
                TopicId = (string?)o["topicId"] ?? SuspectReply.NoTopic,
                Mood = (string?)o["mood"] ?? Moods.Neutral,
                Intent = (string?)o["intent"] ?? ReplyIntents.Question,
            };
        }

        private async Task EnsureToken(CancellationToken ct)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (_token != null && _tokenExpiresMs - now > 60_000) return;
            var auth = _devToken.Length > 0 ? _devToken : null;
            var (code, text) = await Post("/v1/session", new JObject { ["deviceId"] = _deviceId }.ToString(Formatting.None), auth, ct);
            if (code != 200) throw new ActorUnavailableException(code == 0 ? "network" : $"session_{code}");
            var o = JObject.Parse(text);
            _token = (string?)o["token"] ?? throw new ActorUnavailableException("session_token");
            _tokenExpiresMs = (long?)o["expiresAt"] ?? now + 10 * 60_000;
        }

        /// <summary>Returns (status, body); status 0 means no response (offline, DNS, timeout).</summary>
        private Task<(long code, string body)> Post(string path, string json, string? bearer, CancellationToken ct) =>
            Post(path, Encoding.UTF8.GetBytes(json), "application/json", bearer, ct);

        private async Task<(long code, string body)> Post(string path, byte[] payload, string contentType, string? bearer, CancellationToken ct)
        {
            using var req = new UnityWebRequest(_baseUrl + path, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(payload),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = TimeoutSeconds,
            };
            req.SetRequestHeader("Content-Type", contentType);
            if (bearer != null) req.SetRequestHeader("Authorization", "Bearer " + bearer);
            using (ct.Register(req.Abort))
                await req.SendWebRequest();
            ct.ThrowIfCancellationRequested();
            var code = req.result == UnityWebRequest.Result.ConnectionError ? 0 : req.responseCode;
            return (code, req.downloadHandler?.text ?? "");
        }
    }
}
