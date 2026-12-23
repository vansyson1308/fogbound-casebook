#nullable enable
#if STEAM
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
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

    }

    public sealed class SteamPlatformAchievements : IPlatformAchievements
    {
        public void Unlock(string achievementId)
        {
            if (!Steam.Ready) return;
            SteamUserStats.SetAchievement(CoreAchievements.PlatformIds(achievementId).steam);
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
    /// what Steam says; "buying" opens the store overlay. Prices come from Steam's store page, so the shop lists nothing.
    /// Not part of the first mobile release.
    /// </summary>
    public sealed class SteamPurchases : IPurchases
    {
        private IEntitlementJournal? _journal;

        public bool Configured => Steam.Ready;
        public event Action<GrantInfo>? Granted;
        public event Action<string>? Revoked { add { } remove { } }

        public void Attach(IEntitlementJournal journal) => _journal = journal;

        public Task<CatalogResult> Catalog(CancellationToken ct) => Task.FromResult(new CatalogResult(StoreCallStatus.Ok, Array.Empty<StoreListing>()));

        public async Task<BuyResult> Buy(string id, CancellationToken ct)
        {
            var p = CoreCatalog.Find(id);
            if (p == null || p.Kind != ProductKind.Pack || !Steam.Ready) return new BuyResult(BuyStatus.Unavailable, id);
            await Reconcile(ct);
            if (Owns(p.Grant)) return new BuyResult(BuyStatus.AlreadyOwned, id);
            if (SteamIds.DlcByPack.TryGetValue(p.Grant, out var dlc) && dlc != 0)
                SteamFriends.ActivateGameOverlayToStore(new AppId_t(dlc), EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
            return new BuyResult(BuyStatus.Processing, id, "store_overlay");
        }

        public async Task<RestoreResult> Restore(CancellationToken ct)
        {
            var before = _journal == null ? Array.Empty<string>() : _journal.Records.Keys.ToArray();
            await Reconcile(ct);
            var added = _journal == null ? Array.Empty<string>() : _journal.Records.Keys.Except(before).ToArray();
            return new RestoreResult(!Steam.Ready ? RestoreStatus.Unavailable : added.Length > 0 ? RestoreStatus.Restored : RestoreStatus.AlreadyHere, added);
        }

        public async Task Reconcile(CancellationToken ct)
        {
            if (_journal == null) return;
            foreach (var p in CoreCatalog.Products.Where(p => p.Kind == ProductKind.Pack && Owns(p.Grant) && !_journal.Owns(p.Id)))
            {
                var isNew = await _journal.Grant(p.Id, new EntitlementRecord { EntitlementId = "steam-" + p.Id, Store = "steam", Environment = "steam" });
                Granted?.Invoke(new GrantInfo(p.Id, isNew, GrantSource.Restore, "steam"));
            }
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
