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

        public ServiceSet Build(Func<string, CaseData?> resolveCase)
        {
            var profile = ResolveProfile();
            if (profile != ServicesProfile.Mock)
            {
                // DECISION: Ugs*/Steam* implementations arrive with M3 (UGS) and M4 (Steam). Until then every
                // profile runs on the mocks so builds boot; the warning makes the fallback visible.
                Debug.LogWarning($"[services] profile {profile} not implemented yet; using Mock services.");
            }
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
                Player: player);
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
