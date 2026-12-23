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
    /// Boot calls <see cref="BuildAsync"/> then <see cref="Install"/>; tests call <see cref="Install"/> with fakes.
    /// </summary>
    [CreateAssetMenu(menuName = "Fogbound/Service Locator", fileName = "ServiceLocator")]
    public sealed class ServiceLocator : ScriptableObject
    {
        private const string PlayerIdPref = "fogbound.playerId";

        [SerializeField] private ServicesProfile playerProfile = ServicesProfile.Ugs;
        [SerializeField] private DevConfig? devConfig;

        private static ServiceSet? _current;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        // One per run, also across the restart after "Delete my data": the store connection belongs to the process, and
        // two coordinators would both answer the same payment. Each boot attaches its own save.
        private static IPurchases? _livePurchases;
#endif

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
        /// The service set for this run. <paramref name="build"/> says what the binary may do: server addresses live there
        /// and nowhere else. Device builds add UGS (each part degrades to local when UGS is down).
        /// </summary>
        public async System.Threading.Tasks.Task<ServiceSet> BuildAsync(BuildProfile build, Func<string, CaseData?> resolveCase, System.Threading.CancellationToken ct)
        {
            var set = Build(build, resolveCase);
#if STEAM
            if (ResolveProfile() == ServicesProfile.Steam && Steam.Initialize())
            {
                return set with
                {
                    Purchases = new SteamPurchases(),
                    Player = new SteamPlayer(set.Player),
                    Achievements = new SteamPlatformAchievements(),
                };
            }
#endif
            if (ResolveProfile() != ServicesProfile.Ugs) return set;
            await Ugs.Initialize(ct);
            var config = new UgsRemoteConfig(set.Config);
            await config.Fetch(set.Player.Lang);
            var ugs = set with
            {
                Storage = new UgsStorage(set.Storage),
                Leaderboard = new UgsLeaderboard(set.Leaderboard),
                Config = config,
                Analytics = new UgsAnalytics(set.Analytics),
                Notify = new LocalNotify(),
                Player = new UgsPlayer(set.Player.Id, set.Player.Lang),
                Achievements = MobileAchievements.ForCurrentPlatform() ?? set.Achievements,
            };
            // Speech's cloud fallback reads stt_cloud from the fetched config.
            return ugs with { Ai = Actor(build, ugs.Player.Id, ugs.Config), Speech = SpeechFactory.Create(ugs.Config, ugs.Ai as ITranscriber) };
        }

        /// <summary>The local part of the set: everything that needs no account or network at start.</summary>
        public ServiceSet Build(BuildProfile build, Func<string, CaseData?> resolveCase)
        {
            var name = devConfig != null && !string.IsNullOrEmpty(devConfig.playerName) ? devConfig.playerName : "Detective";
            var player = new MockPlayer(ResolvePlayerId(), name, MockPlayer.SystemLang());
            var config = new MockRemoteConfig(devConfig != null ? devConfig.remoteConfig : new System.Collections.Generic.List<DevConfig.Entry>());
            var ai = Actor(build, player.Id, config);
            return new ServiceSet(
                Storage: new LocalStorage(Path.Combine(Application.persistentDataPath, LocalStorage.FolderName)),
                Ai: ai,
                Speech: SpeechFactory.Create(config, ai as ITranscriber),
                Purchases: Purchases(build),
                Leaderboard: new MockLeaderboard(name),
                Share: Share(),
                Analytics: new MockAnalytics(Application.isEditor && (devConfig == null || devConfig.logAnalytics)),
                Notify: new MockNotify(),
                Config: config,
                Player: player)
            {
                Achievements = new MockPlatformAchievements(),
                Build = build,
            };
        }

        /// <summary>
        /// Live AI only when this build names its server (or DevConfig does, in the Editor). Otherwise typed questions are
        /// matched on the device and answered from the written dialogue. The Editor shows the same thing players get.
        /// </summary>
        private IAiActor Actor(BuildProfile build, string deviceId, IRemoteConfig config)
        {
            Func<string> modelClass = () => config.Get(RemoteKeys.AiModelClass, RemoteKeys.AiModelClassDefault);
#if UNITY_EDITOR
            if (devConfig != null && devConfig.useLiveAi && !string.IsNullOrEmpty(devConfig.proxyUrl))
                return new ProxyAiActor(devConfig.proxyUrl, deviceId, devConfig.devToken, modelClass);
#endif
            return build.LiveAi ? new ProxyAiActor(build.AiUrl, deviceId, "", modelClass) : (IAiActor)new WrittenDialogue();
        }

        /// <summary>
        /// Whether this project holds the store package (com.unity.purchasing): the one switch between a release that sells
        /// and one that is free.
        /// DECISION: the first release is free, so the package is left out, not only unused. Unity IAP 5.4.4 sends device
        /// ids to Unity at every sign-in by itself, also when nothing is on sale (docs/release/DATA_MAP.md, D13).
        /// How to put it back: docs/release/SELLING_PACK1.md.
        /// </summary>
#if FOGBOUND_IAP
        public static bool HasStorePackage => true;
#else
        public static bool HasStorePackage => false;
#endif

        private static IPurchases Purchases(BuildProfile build)
        {
            switch (build.Commerce(Application.isEditor))
            {
                case CommerceMode.Scripted: return new MockPurchases();
#if FOGBOUND_IAP && (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                case CommerceMode.Live: return _livePurchases ??= new PurchaseCoordinator(new UnityStoreGateway(), new HttpEntitlementVerifier(build.CommerceUrl));
#endif
                default: return new UnavailablePurchases();
            }
        }

        private static IShare Share()
        {
            if (Application.isEditor) return new MockShare();
            return Application.isMobilePlatform ? new NativeShare() : (IShare)new NoShare();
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
