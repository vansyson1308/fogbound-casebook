#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.Analytics;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.RemoteConfig;
using UnityEngine;

namespace Fogbound.Services
{
    using SaveData = Fogbound.Core.SaveData;

    /// <summary>
    /// Unity Gaming Services bring-up for device builds: Core init + anonymous sign-in. Every UGS service below degrades
    /// to local behaviour when this fails (offline first launch, no project link), so the game never blocks on it.
    /// </summary>
    public static class Ugs
    {
        public static bool Ready { get; private set; }

        /// <summary>This build belongs to a Unity project. Without one nothing ever leaves the device through UGS.</summary>
        public static bool Linked => !string.IsNullOrEmpty(Application.cloudProjectId);

        /// <summary>After the account is deleted: nothing more is sent until the next <see cref="Initialize"/>.</summary>
        internal static void Closed() => Ready = false;

        public static async Task<bool> Initialize(CancellationToken ct, int timeoutMs = 6000)
        {
            // No project linked: there is no server to reach, so nothing is attempted.
            if (!Linked) return Ready = false;
            try
            {
                var init = Init();
                if (await Task.WhenAny(init, Task.Delay(timeoutMs, ct)) != init) throw new TimeoutException("UGS init timed out");
                await init;
                Ready = true;
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                Debug.LogWarning($"[ugs] unavailable, running local-only: {e.Message}");
                Ready = false;
            }
            return Ready;
        }

        private static async Task Init()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public sealed class UgsPlayer : IPlayer
    {
        private readonly string _fallbackId;
        private readonly string _lang;

        public UgsPlayer(string fallbackId, string lang)
        {
            _fallbackId = fallbackId;
            _lang = lang;
        }

        public string Id => Ugs.Ready ? AuthenticationService.Instance.PlayerId : _fallbackId;
        public string Name => Ugs.Ready && !string.IsNullOrEmpty(AuthenticationService.Instance.PlayerName) ? AuthenticationService.Instance.PlayerName : "Detective";
        public string Lang => _lang;
    }

    /// <summary>
    /// Local-first save with a Cloud Save mirror. DECISION: the device copy is the truth (offline play, instant
    /// writes); every write is mirrored best-effort, and a fresh install restores from the cloud copy. Only what
    /// <see cref="CloudCopy"/> lets through is uploaded: no typed words, no purchase rights.
    /// </summary>
    public sealed class UgsStorage : IStorage, ICloudCopy
    {
        private readonly IStorage _local;
        private Task _mirror = Task.CompletedTask;
        private string? _next;

        public UgsStorage(IStorage local) => _local = local;

        public bool Paused { get; set; }

        public async Task<string?> Get(string key)
        {
            var local = await _local.Get(key);
            if (local != null || !Ugs.Ready || Paused || key != SaveData.StorageKey) return local;
            try
            {
                var items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string> { key });
                if (Paused || !items.TryGetValue(key, out var item)) return null;
                // Copies made by older test builds are cleaned on the way back too.
                var json = CloudCopy.Outgoing(key, item.Value.GetAsString());
                if (json != null) await _local.Set(key, json);
                return json;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ugs] cloud restore failed: {e.Message}");
                return null;
            }
        }

        public Task DeleteAll() => _local.DeleteAll();

        public async Task DeleteCloudCopy()
        {
            Paused = true;
            if (!Reachable()) return;
            _next = null;
            // An upload already on its way must land before the deletion, not after it.
            await _mirror;
            await CloudSaveService.Instance.Data.Player.DeleteAllAsync(new Unity.Services.CloudSave.Models.Data.Player.DeleteAllOptions());
        }

        public async Task DeleteAccount()
        {
            if (!Reachable()) return;
            await AuthenticationService.Instance.DeleteAccountAsync();
            Ugs.Closed();
        }

        /// <summary>False when there is no cloud at all (nothing to delete); throws when there is one but not now.</summary>
        private static bool Reachable()
        {
            if (!Ugs.Linked) return false;
            return Ugs.Ready ? true : throw new InvalidOperationException("cloud services are out of reach");
        }

        public async Task Set(string key, string json)
        {
            await _local.Set(key, json);
            if (!Ugs.Ready || Paused || key != SaveData.StorageKey) return;
            _next = json;
            if (_mirror.IsCompleted) _mirror = Mirror();
        }

        /// <summary>One upload at a time; while one runs only the newest save waits, so an old save never lands last.</summary>
        private async Task Mirror()
        {
            while (_next != null && !Paused)
            {
                var json = CloudCopy.Outgoing(SaveData.StorageKey, _next);
                _next = null;
                if (json == null) return;
                try
                {
                    await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { [SaveData.StorageKey] = json });
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[ugs] cloud mirror failed: {e.Message}");
                }
            }
        }
    }

    /// <summary>
    /// UGS Leaderboards. DECISION: every daily bucket <c>me_yyyyMMdd</c> maps to one dashboard leaderboard
    /// <see cref="DailyBoard"/> with a daily reset at 00:00 UTC (dashboard ids can't be created per day); the date
    /// travels in metadata and old days are archived by the reset.
    /// </summary>
    public sealed class UgsLeaderboard : ILeaderboard
    {
        public const string DailyBoard = "morning_edition";

        private readonly ILeaderboard _offline;

        public UgsLeaderboard(ILeaderboard offline) => _offline = offline;

        public static string BoardFor(string boardId) => boardId.StartsWith("me_") ? DailyBoard : boardId;

        public async Task Submit(string boardId, int score, LeaderboardMeta meta)
        {
            await _offline.Submit(boardId, score, meta);
            if (!Ugs.Ready) throw new InvalidOperationException("leaderboards offline");
            await LeaderboardsService.Instance.AddPlayerScoreAsync(BoardFor(boardId), score,
                new AddPlayerScoreOptions { Metadata = new { assisted = meta.Assisted, questions = meta.Questions, date = meta.Date } });
        }

        public async Task<IReadOnlyList<Entry>> Top(string boardId, int n)
        {
            if (!Ugs.Ready) return await _offline.Top(boardId, n);
            var page = await LeaderboardsService.Instance.GetScoresAsync(BoardFor(boardId), new GetScoresOptions { Limit = n, IncludeMetadata = true });
            return page.Results.Select(e => new Entry(e.Rank + 1, e.PlayerName, (int)e.Score, Assisted(e.Metadata))).ToArray();
        }

        private static bool Assisted(string? metadata)
        {
            if (string.IsNullOrEmpty(metadata)) return false;
            try
            {
                return (bool?)JObject.Parse(metadata!)["assisted"] ?? false;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }

    /// <summary>UGS Remote Config with in-build defaults until (or unless) the fetch succeeds.</summary>
    public sealed class UgsRemoteConfig : IRemoteConfig
    {
        private struct UserAttributes { }
        private struct AppAttributes { public string lang; }

        private readonly IRemoteConfig _defaults;
        private bool _fetched;

        public UgsRemoteConfig(IRemoteConfig defaults) => _defaults = defaults;

        public async Task Fetch(string lang, int timeoutMs = 3000)
        {
            if (!Ugs.Ready) return;
            try
            {
                var fetch = RemoteConfigService.Instance.FetchConfigsAsync(new UserAttributes(), new AppAttributes { lang = lang });
                if (await Task.WhenAny(fetch, Task.Delay(timeoutMs)) == fetch)
                {
                    await fetch;
                    _fetched = true;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ugs] remote config fetch failed: {e.Message}");
            }
        }

        public T Get<T>(string key, T fallback)
        {
            if (!_fetched || !RemoteConfigService.Instance.appConfig.HasKey(key)) return _defaults.Get(key, fallback);
            var cfg = RemoteConfigService.Instance.appConfig;
            object? value = null;
            if (fallback is bool b) value = cfg.GetBool(key, b);
            else if (fallback is int i) value = cfg.GetInt(key, i);
            else if (fallback is float f) value = cfg.GetFloat(key, f);
            else if (typeof(T) == typeof(string)) value = cfg.GetString(key, fallback as string ?? "");
            return value is T t ? t : _defaults.Get(key, fallback);
        }
    }

    /// <summary>
    /// UGS Analytics custom events (names/params of GDD §19.1; the event schema must exist in the dashboard).
    /// Also keeps the in-memory ring of <see cref="MockAnalytics"/> for the debug overlay.
    /// Nothing is sent before <see cref="SetConsent"/> says yes; the boot passes on the player's stored answer.
    /// </summary>
    public sealed class UgsAnalytics : IAnalytics
    {
        private readonly IAnalytics _local;
        private bool _consent;

        public UgsAnalytics(IAnalytics local) => _local = local;

        public void SetConsent(bool granted)
        {
            _consent = granted;
            _local.SetConsent(granted);
            if (!Ugs.Ready) return;
            var consent = UnityEngine.UnityConsent.EndUserConsent.GetConsentState();
            consent.AnalyticsIntent = granted ? UnityEngine.UnityConsent.ConsentStatus.Granted : UnityEngine.UnityConsent.ConsentStatus.Denied;
            UnityEngine.UnityConsent.EndUserConsent.SetConsentState(consent);
        }

        public bool AsksConsent => Ugs.Linked;

        // Written by com.unity.services.analytics 6.3.0 (AnalyticsForgetter); 2 = Unity has received the request. The
        // package has no public way to ask. Check both when the package is updated: a wrong key never reports success.
        private const string DeletionStatusPref = "unity.services.analytics.data_deletion_status";
        private const int DeletionReceived = 2;

        /// <summary>Needs consent to be withdrawn first (the package refuses otherwise). Ends when Unity has the request.</summary>
        public async Task RequestDataDeletion()
        {
            await _local.RequestDataDeletion();
            if (!Ugs.Linked) return;
            if (!Ugs.Ready) throw new InvalidOperationException("analytics is out of reach");
            AnalyticsService.Instance.RequestDataDeletion();
            for (var i = 0; i < 40; i++)
            {
                if (PlayerPrefs.GetInt(DeletionStatusPref) == DeletionReceived) return;
                await Task.Delay(200);
            }
            throw new TimeoutException("the analytics deletion request is not confirmed yet");
        }

        public void Event(string name, IDictionary<string, object>? props = null)
        {
            _local.Event(name, props);
            if (!Ugs.Ready || !_consent) return;
            try
            {
                var e = new CustomEvent(name);
                if (props != null)
                    foreach (var kv in props) e.Add(kv.Key, kv.Value is bool || kv.Value is int || kv.Value is long || kv.Value is float || kv.Value is double ? kv.Value : kv.Value?.ToString());
                AnalyticsService.Instance.RecordEvent(e);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ugs] analytics '{name}' dropped: {ex.Message}");
            }
        }

        public void Milestone(string name) => Event("milestone", new Dictionary<string, object> { ["name"] = name });
    }
}
