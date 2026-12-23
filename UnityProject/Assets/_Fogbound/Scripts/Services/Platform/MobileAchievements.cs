#nullable enable
using UnityEngine;
using CoreAchievements = Fogbound.Core.Achievements;

namespace Fogbound.Services
{
    /// <summary>
    /// Game Center (iOS) and Google Play Games (Android) achievement hooks, independent of UGS. Ids come from
    /// <see cref="CoreAchievements.PlatformIds"/>; the store-side setup (achievement records, Play Games app id and
    /// games-ids.xml) is the owner's — see docs/ACHIEVEMENTS.md. Until it exists both report nothing and log once.
    /// </summary>
    public static class MobileAchievements
    {
        /// <summary>
        /// The platform's achievements service on device; null in the Editor and on desktop (mock/Steam), and in builds
        /// without the define FOGBOUND_GAMECENTER (the first release: nobody is asked to sign in to an empty service).
        /// </summary>
        public static IPlatformAchievements? ForCurrentPlatform()
        {
#if UNITY_IOS && FOGBOUND_GAMECENTER && !UNITY_EDITOR
            return new GameCenterAchievements();
#elif UNITY_ANDROID && FOGBOUND_GAMECENTER && !UNITY_EDITOR
            return new PlayGamesAchievements();
#else
            return null;
#endif
        }
    }

    /// <summary>
    /// Game Center through <c>Plugins/iOS/FogboundGameKit.mm</c> (GameKit; Unity's Social API is deprecated). Signs in
    /// on creation; unlocks earned before sign-in finishes are queued natively and reported once it succeeds.
    /// </summary>
    public sealed class GameCenterAchievements : IPlatformAchievements
    {
#if UNITY_IOS && FOGBOUND_GAMECENTER && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FBGameKit_Authenticate();
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void FBGameKit_Report(string identifier);
#else
        // "__Internal" symbols exist only in the iOS player.
        private static void FBGameKit_Authenticate() { }
        private static void FBGameKit_Report(string identifier) => Debug.Log($"[achievements] Game Center (device only): {identifier}");
#endif

        public GameCenterAchievements() => FBGameKit_Authenticate();

        public void Unlock(string achievementId) => FBGameKit_Report(CoreAchievements.PlatformIds(achievementId).gameCenter);
    }

    /// <summary>
    /// Google Play Games Services v2 over JNI (no Unity plugin). Needs the owner's Gradle dependency
    /// <c>com.google.android.gms:play-services-games-v2</c>, the APP_ID meta-data and games-ids.xml (resource names
    /// <c>achievement_&lt;id&gt;</c>); without them it disables itself on the first unlock.
    /// </summary>
    public sealed class PlayGamesAchievements : IPlatformAchievements
    {
#if UNITY_ANDROID && FOGBOUND_GAMECENTER && !UNITY_EDITOR
        private bool _initialized;
        private bool _disabled;
#endif

        public void Unlock(string achievementId)
        {
#if UNITY_ANDROID && FOGBOUND_GAMECENTER && !UNITY_EDITOR
            if (_disabled) return;
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                if (!_initialized)
                {
                    using var sdk = new AndroidJavaClass("com.google.android.gms.games.PlayGamesSdk");
                    sdk.CallStatic("initialize", activity);
                    _initialized = true;
                }
                var resourceName = CoreAchievements.PlatformIds(achievementId).playGames;
                using var resources = activity.Call<AndroidJavaObject>("getResources");
                var resId = resources.Call<int>("getIdentifier", resourceName, "string", activity.Call<string>("getPackageName"));
                if (resId == 0)
                {
                    Debug.LogWarning($"[achievements] {resourceName} missing from games-ids.xml; skipped.");
                    return;
                }
                var playId = resources.Call<string>("getString", resId);
                using var games = new AndroidJavaClass("com.google.android.gms.games.PlayGames");
                using var client = games.CallStatic<AndroidJavaObject>("getAchievementsClient", activity);
                client.Call("unlock", playId);
            }
            catch (AndroidJavaException e)
            {
                // Play Games SDK not in the build (owner setup pending): stop trying for this session.
                _disabled = true;
                Debug.Log("[achievements] Play Games unavailable: " + e.Message);
            }
#else
            Debug.Log($"[achievements] Play Games only runs on Android devices ({achievementId}).");
#endif
        }
    }
}
