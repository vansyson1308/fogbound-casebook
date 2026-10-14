#nullable enable
#if STEAM
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Steamworks;
using UnityEngine;
using CoreAchievements = Fogbound.Core.Achievements;
using CoreCatalog = Fogbound.Core.StoreCatalog;

namespace Fogbound.Services
{
    /// <summary>
    /// Steamworks.NET bring-up for the Steam build (scripting define STEAM). The Steam client must be running;
    /// without it Init fails and the game keeps its local services. App and DLC ids are the owner's (Steamworks
    /// partner site) and live in <see cref="SteamIds"/>.
    /// </summary>
    public static class Steam
    {
        public static bool Ready { get; private set; }

        public static bool Initialize()
        {
            if (Ready) return true;
            try
            {
                if (SteamAPI.RestartAppIfNecessary(new AppId_t(SteamIds.App)))
                {
                    Application.Quit();
                    return false;
                }
                Ready = SteamAPI.Init();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[steam] init failed: {e.Message}");
                Ready = false;
            }
            if (Ready) Application.quitting += SteamAPI.Shutdown;
            return Ready;
        }

        /// <summary>Pump Steam callbacks once per frame (called by the Bootstrapper's update hook).</summary>
        public static void RunCallbacks()
        {
            if (Ready) SteamAPI.RunCallbacks();
        }

        /// <summary>Steam Deck / Big Picture: the on-screen keyboard has to be asked for.</summary>
        public static bool WantsGamepadKeyboard => Ready && (SteamUtils.IsSteamRunningOnSteamDeck() || SteamUtils.IsSteamInBigPictureMode());

        /// <summary>Shows Steam's floating keyboard over a text field (screen rect in pixels, top-left origin).</summary>
        public static void ShowGamepadKeyboard(RectInt field)
        {
            if (!WantsGamepadKeyboard) return;
            SteamUtils.ShowFloatingGamepadTextInput(EFloatingGamepadTextInputMode.k_EFloatingGamepadTextInputModeModeSingleLine,
                field.x, field.y, field.width, field.height);
        }
    }

    /// <summary>DECISION: placeholder ids until the owner creates the Steam app and DLC (steam_appid.txt uses App).</summary>
    public static class SteamIds
    {
        public const uint App = 480; // Valve's public test app (Spacewar) until the real AppID exists.
        public static readonly IReadOnlyDictionary<string, uint> DlcByPack = new Dictionary<string, uint> { [CoreCatalog.Pack1] = 0 };

        /// <summary>Game achievement id → Steam API name (create these in Steamworks → Achievements).</summary>
        public static readonly IReadOnlyDictionary<string, string> Achievements = CoreAchievements.All.ToDictionary(id => id, id => "ACH_" + id.ToUpperInvariant());
    }

    public sealed class SteamPlatformAchievements : IPlatformAchievements
    {
        public void Unlock(string achievementId)
        {
            if (!Steam.Ready || !SteamIds.Achievements.TryGetValue(achievementId, out var api)) return;
            SteamUserStats.SetAchievement(api);
            SteamUserStats.StoreStats();
        }
    }

    public sealed class SteamPlayer : IPlayer
    {
        private readonly IPlayer _fallback;

        public SteamPlayer(IPlayer fallback) => _fallback = fallback;

        public string Id => Steam.Ready ? SteamUser.GetSteamID().m_SteamID.ToString() : _fallback.Id;
        public string Name => Steam.Ready ? SteamFriends.GetPersonaName() : _fallback.Name;
        public string Lang => _fallback.Lang;
    }

    /// <summary>
    /// Steam: the base game includes Chapter 1 + Pack 1 (premium, Design Bible §6); later packs are DLC. Ownership is
    /// what Steam says; "buying" opens the store overlay. Prices come from Steam's store page.
    /// </summary>
    public sealed class SteamPurchases : IPurchases
    {
        public event Action<string>? Granted;

        public Task<IReadOnlyList<Product>> Catalog() => Task.FromResult<IReadOnlyList<Product>>(
            CoreCatalog.Products.Where(p => p.Kind == Core.ProductKind.Pack)
                .Select(p => new Product(p.Id, "ui.shop." + p.Id, "", false)).ToArray());

        public Task<PurchaseResult> Buy(string id)
        {
            var p = CoreCatalog.Find(id);
            if (p == null || p.Kind != Core.ProductKind.Pack || !Steam.Ready) return Task.FromResult(new PurchaseResult(false, id, "unavailable"));
            if (Owns(p.Grant)) return Task.FromResult(new PurchaseResult(true, id));
            if (SteamIds.DlcByPack.TryGetValue(p.Grant, out var dlc) && dlc != 0)
                SteamFriends.ActivateGameOverlayToStore(new AppId_t(dlc), EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
            return Task.FromResult(new PurchaseResult(false, id, "verification_pending"));
        }

        public Task<IReadOnlyList<string>> Owned() => Task.FromResult<IReadOnlyList<string>>(
            CoreCatalog.Products.Where(p => p.Kind == Core.ProductKind.Pack && Owns(p.Grant)).Select(p => p.Id).ToArray());

        public async Task<IReadOnlyList<string>> Restore()
        {
            var owned = await Owned();
            foreach (var id in owned) Granted?.Invoke(id);
            return owned;
        }

        private static bool Owns(string pack)
        {
            if (!SteamIds.DlcByPack.TryGetValue(pack, out var dlc)) return false;
            // Pack 1 ships in the premium base game on Steam.
            return dlc == 0 ? Steam.Ready : Steam.Ready && SteamApps.BIsDlcInstalled(new AppId_t(dlc));
        }
    }
}
#endif
