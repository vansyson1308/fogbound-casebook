#nullable enable
using System;
using System.IO;
using Fogbound.Core;
using UnityEngine;

namespace Fogbound.Services
{
    public enum ServicesProfile { Mock, Ugs, Steam }

    /// <summary>
    /// Picks and holds the service set for this run. The only static mutable state in the game (CLAUDE.md).
    /// Boot calls <see cref="Build"/> then <see cref="Install"/>; tests call <see cref="Install"/> with fakes.
    /// </summary>
    [CreateAssetMenu(menuName = "Fogbound/Service Locator", fileName = "ServiceLocator")]
    public sealed class ServiceLocator : ScriptableObject
    {
        private const string PlayerIdPref = "fogbound.playerId";

        [SerializeField] private ServicesProfile playerProfile = ServicesProfile.Ugs;
        [Tooltip("Deployed Fogbound proxy (Cloudflare Worker) for device builds. Empty = scripted mock actor.")]
        [SerializeField] private string proxyUrl = "";
        [SerializeField] private DevConfig? devConfig;

        private static ServiceSet? _current;

        public static bool IsReady => _current != null;

        public static ServiceSet Current =>
            _current ?? throw new InvalidOperationException("Services are not installed — the Boot scene must run first.");

        public static void Install(ServiceSet set) => _current = set ?? throw new ArgumentNullException(nameof(set));

        public static void Uninstall() => _current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode() => _current = null;

        public DevConfig? DevConfig => devConfig;

        /// <summary>The profile device builds use (Editor ignores it).</summary>
        public ServicesProfile PlayerProfile => playerProfile;

        public string ProxyUrl => proxyUrl;

        /// <summary>Mock in the Editor (unless DevConfig overrides it), Steam on STEAM builds, otherwise the configured player profile.</summary>
        public ServicesProfile ResolveProfile()
        {
#if UNITY_EDITOR
            return devConfig != null && devConfig.overrideEditorProfile ? devConfig.editorProfile : ServicesProfile.Mock;
#elif STEAM
            return ServicesProfile.Steam;
#else
            return playerProfile;
#endif
        }

        /// <summary>
        /// Device builds (Ugs profile): UGS init + anonymous sign-in, then UGS storage mirror, leaderboards, remote
        /// config, analytics and local notifications over the local mocks (each degrades to local when UGS is down).
        /// Mock profile (Editor, tests): <see cref="Build"/>.
        /// </summary>
        public async System.Threading.Tasks.Task<ServiceSet> BuildAsync(Func<string, CaseData?> resolveCase, System.Threading.CancellationToken ct)
        {
            var set = Build(resolveCase);
#if STEAM
            if (ResolveProfile() == ServicesProfile.Steam && Steam.Initialize())
            {
                var steamPurchases = new SteamPurchases();
                return set with
                {
                    Purchases = steamPurchases,
                    Player = new SteamPlayer(set.Player),
                    Achievements = new SteamPlatformAchievements(),
                };
            }
#endif
            if (ResolveProfile() != ServicesProfile.Ugs) return set;
            await Ugs.Initialize(ct);
            var config = new UgsRemoteConfig(set.Config);
            await config.Fetch(set.Player.Lang);
            var analytics = new UgsAnalytics(set.Analytics);
            analytics.Start();
            var ugs = set with
            {
                Storage = new UgsStorage(set.Storage),
                // Real store purchases need the proxy for receipt checks; without one the mock store stays (dev builds).
                Purchases = set.Ai is IReceiptVerifier verifier ? new UgsPurchases(verifier) : set.Purchases,
                Leaderboard = new UgsLeaderboard(set.Leaderboard),
                Config = config,
                Analytics = analytics,
                Notify = new LocalNotify(),
                Player = new UgsPlayer(set.Player.Id, set.Player.Lang),
                // Game Center / Play Games on device; the mock keeps recording in the Editor.
                Achievements = MobileAchievements.ForCurrentPlatform() ?? set.Achievements,
            };
            // Speech's cloud fallback reads stt_cloud from the fetched config.
            return ugs with { Speech = SpeechFactory.Create(ugs.Config, ugs.Ai as ITranscriber) };
        }

        public ServiceSet Build(Func<string, CaseData?> resolveCase)
        {
            // Steam services are layered on in BuildAsync (Steamworks init); storage/analytics stay local on Steam.
            var set = BuildMock(resolveCase);
            var config = set.Config;
            var actor = LiveActor(set.Player.Id, () => config.Get(RemoteKeys.AiModelClass, RemoteKeys.AiModelClassDefault));
            if (actor != null) set = set with { Ai = actor };
            return set with { Speech = SpeechFactory.Create(set.Config, actor as ITranscriber) };
        }

        /// <summary>The proxy actor when one is configured (DevConfig in the Editor, proxyUrl in builds), else null.</summary>
        private IAiActor? LiveActor(string deviceId, Func<string> modelClass)
        {
#if UNITY_EDITOR
            if (devConfig == null || !devConfig.useLiveAi || string.IsNullOrEmpty(devConfig.proxyUrl)) return null;
            return new ProxyAiActor(devConfig.proxyUrl, deviceId, devConfig.devToken, modelClass);
#else
            return string.IsNullOrEmpty(proxyUrl) ? null : new ProxyAiActor(proxyUrl, deviceId, "", modelClass);
#endif
        }

        private ServiceSet BuildMock(Func<string, CaseData?> resolveCase)
        {
            var name = devConfig != null && !string.IsNullOrEmpty(devConfig.playerName) ? devConfig.playerName : "Detective";
            var player = new MockPlayer(ResolvePlayerId(), name, MockPlayer.SystemLang());
            return new ServiceSet(
                Storage: new MockStorage(Path.Combine(Application.persistentDataPath, "mock_storage")),
                Ai: new MockAiActor(resolveCase),
                Speech: new MockSpeech(),
                Purchases: new MockPurchases(),
                Leaderboard: new MockLeaderboard(name),
                Share: new MockShare(),
                Analytics: new MockAnalytics(devConfig == null || devConfig.logAnalytics),
                Notify: new MockNotify(),
                Config: new MockRemoteConfig(devConfig != null ? devConfig.remoteConfig : new System.Collections.Generic.List<DevConfig.Entry>()),
                Player: player)
            {
                Achievements = new MockPlatformAchievements(),
            };
        }

        private string ResolvePlayerId()
        {
            if (devConfig != null && !string.IsNullOrEmpty(devConfig.playerIdOverride)) return devConfig.playerIdOverride;
            var id = PlayerPrefs.GetString(PlayerIdPref, "");
            if (string.IsNullOrEmpty(id))
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PlayerIdPref, id);
                PlayerPrefs.Save();
            }
            return id;
        }
    }
}
