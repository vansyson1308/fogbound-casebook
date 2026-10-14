using System;
using System.Threading.Tasks;
using Fogbound.Core;
using Fogbound.Services;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Fogbound.Runtime
{
    /// <summary>What every screen can reach: services, the save, the theme. Created once by the Bootstrapper.</summary>
    public sealed class GameContext
    {
        public GameContext(ServiceSet services, SaveStore save, FogboundTheme theme)
        {
            Services = services ?? throw new ArgumentNullException(nameof(services));
            Save = save ?? throw new ArgumentNullException(nameof(save));
            Theme = theme != null ? theme : throw new ArgumentNullException(nameof(theme));
        }

        public ServiceSet Services { get; }
        public SaveStore Save { get; }
        public FogboundTheme Theme { get; }
        public SettingsData Settings => Save.Current.Settings;

        public event Action<SettingsData> SettingsChanged;

        public async Task UpdateSettings(Func<SettingsData, SettingsData> change)
        {
            var next = change(Settings);
            await Save.Update(d => d with { Settings = next });
            await ApplyLocale(next.Lang);
            SettingsChanged?.Invoke(next);
        }

        /// <summary>Selects the Localization locale for a language code; unknown codes keep the current locale.</summary>
        public static async Task ApplyLocale(string lang)
        {
            await LocalizationSettings.InitializationOperation.Task;
            var locale = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(lang));
            if (locale == null)
            {
                Debug.LogWarning($"[l10n] no locale for '{lang}'");
                return;
            }
            if (LocalizationSettings.SelectedLocale != locale) LocalizationSettings.SelectedLocale = locale;
        }
    }
}
