using System;
using System.Collections.Generic;
using System.Linq;
using Fogbound.Services;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Boot scene entry point: cases index → services → save → locale + string tables → app_open → first screen.
    /// </summary>
    public sealed class Bootstrapper : MonoBehaviour
    {
        [SerializeField] private ServiceLocator locator;
        [SerializeField] private FogboundTheme theme;
        [SerializeField] private ArtCatalog art;
        [SerializeField] private ScreenCatalog screens;
        [SerializeField] private SfxCatalog sfx;
        [SerializeField] private ScreenRouter router;
        [SerializeField] private ScreenBase firstScreen;

        public GameContext Context { get; private set; }

        /// <summary>True once the first screen is on screen (PlayMode tests wait for it).</summary>
        public bool IsBooted { get; private set; }

        public ScreenRouter Router => router;

        private async Awaitable Start()
        {
            // Read the token once: after a fast scene reload this object may be destroyed mid-boot, and the property
            // itself throws on a destroyed MonoBehaviour.
            var ct = destroyCancellationToken;
            try
            {
                var cases = new CaseRepository();
                await cases.LoadIndex(ct);
                foreach (var entry in cases.Index.Where(e => !e.InPack)) await cases.Load(entry.Id, ct);

                // Tests may install their own services (temp storage, scripted actor) before loading Boot.
                var services = ServiceLocator.IsReady ? ServiceLocator.Current : await locator.BuildAsync(cases.Find, ct);
                ServiceLocator.Install(services);

                var save = new SaveStore(services.Storage);
                await save.Load();
                if (save.IsFresh)
                    await save.Save(save.Current with { Settings = save.Current.Settings with { Lang = services.Player.Lang } });
                ct.ThrowIfCancellationRequested();

                var loc = new Loc();
                Context = new GameContext(services, save, theme, art, cases, loc)
                {
                    Screens = screens,
                    Sfx = new Sfx(sfx, gameObject.AddComponent<AudioSource>()),
                };
                PackPaths.CdnBase = services.Config.Get(PackPaths.RemoteConfigKey, PackPaths.DefaultCdnBase);
                Context.Shop = new Shop(Context, new PackInstaller(cases, art));
                await GameContext.ApplyLocale(save.Current.Settings.Lang);
                await loc.Preload();
                ct.ThrowIfCancellationRequested();

                services.Analytics.SetConsent(save.Current.Settings.Analytics);
                services.Analytics.Event("app_open", new Dictionary<string, object>
                {
                    ["version"] = Application.version,
                    ["platform"] = Application.platform.ToString(),
                    ["lang"] = save.Current.Settings.Lang,
                });

                router.Init(Context);
                router.Push(firstScreen);
                IsBooted = true;
                _ = DailyNotifications.Replan(Context);
                _ = Context.Shop.InstallOwnedPacks(ct);
            }
            catch (OperationCanceledException)
            {
                // Boot object destroyed mid-boot (scene unloaded) — nothing to do.
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

#if STEAM
        private void Update() => Fogbound.Services.Steam.RunCallbacks();
#endif

        private void OnApplicationPause(bool paused)
        {
            if (paused) _ = Context?.ActiveCase?.Flush();
        }

        private void OnDestroy() => Context?.CloseCase();
    }
}
