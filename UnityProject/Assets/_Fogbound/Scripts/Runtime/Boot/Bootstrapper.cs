using System;
using System.Collections.Generic;
using Fogbound.Services;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Boot scene entry point: services → save → settings → app_open → first screen.
    /// </summary>
    public sealed class Bootstrapper : MonoBehaviour
    {
        [SerializeField] private ServiceLocator locator;
        [SerializeField] private FogboundTheme theme;
        [SerializeField] private ScreenRouter router;
        [SerializeField] private ScreenBase firstScreen;

        public GameContext Context { get; private set; }

        /// <summary>True once the first screen is on screen (PlayMode tests wait for it).</summary>
        public bool IsBooted { get; private set; }

        private async Awaitable Start()
        {
            try
            {
                // DECISION: the case catalog (StreamingAssets/Addressables) arrives in M1; the mock actor resolves no case until then.
                var services = locator.Build(_ => null);
                ServiceLocator.Install(services);

                var save = new SaveStore(services.Storage);
                await save.Load();
                if (save.IsFresh)
                    await save.Save(save.Current with { Settings = save.Current.Settings with { Lang = services.Player.Lang } });
                destroyCancellationToken.ThrowIfCancellationRequested();

                Context = new GameContext(services, save, theme);
                await GameContext.ApplyLocale(save.Current.Settings.Lang);
                destroyCancellationToken.ThrowIfCancellationRequested();

                services.Analytics.Event("app_open", new Dictionary<string, object>
                {
                    ["version"] = Application.version,
                    ["platform"] = Application.platform.ToString(),
                    ["lang"] = save.Current.Settings.Lang,
                });

                router.Init(Context);
                router.Push(firstScreen);
                IsBooted = true;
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
    }
}
