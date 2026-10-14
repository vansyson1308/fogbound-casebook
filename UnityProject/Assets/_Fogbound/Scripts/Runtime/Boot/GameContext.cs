using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using Fogbound.Services;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Fogbound.Runtime
{
    /// <summary>What every screen can reach: services, the save, theme, art, strings, cases. Created once by the Bootstrapper.</summary>
    public sealed class GameContext
    {
        public GameContext(ServiceSet services, SaveStore save, FogboundTheme theme, ArtCatalog art, CaseRepository cases, Loc loc)
        {
            Services = services ?? throw new ArgumentNullException(nameof(services));
            Save = save ?? throw new ArgumentNullException(nameof(save));
            Theme = theme != null ? theme : throw new ArgumentNullException(nameof(theme));
            Art = art != null ? art : throw new ArgumentNullException(nameof(art));
            Cases = cases ?? throw new ArgumentNullException(nameof(cases));
            Loc = loc ?? throw new ArgumentNullException(nameof(loc));
        }

        public ServiceSet Services { get; }
        public SaveStore Save { get; }
        public FogboundTheme Theme { get; }
        public ArtCatalog Art { get; }
        public CaseRepository Cases { get; }
        public Loc Loc { get; }
        public ScreenCatalog Screens { get; set; }

        /// <summary>One-shot effects; silent unless the Bootstrapper wires a catalog.</summary>
        public Sfx Sfx { get; set; } = Sfx.Silent;
        public SettingsData Settings => Save.Current.Settings;

        /// <summary>Set when the player refuses the mic: the mic stays hidden for the rest of this app session.</summary>
        public bool VoiceRefused { get; set; }

        public bool VoiceAvailable => Services.Speech.Available && !VoiceRefused;

        /// <summary>The story case currently open, if any.</summary>
        public CaseController ActiveCase { get; private set; }

        public event Action<SettingsData> SettingsChanged;

        public async Task UpdateSettings(Func<SettingsData, SettingsData> change)
        {
            var next = change(Settings);
            var langChanged = next.Lang != Settings.Lang;
            await Save.Update(d => d with { Settings = next });
            if (langChanged)
            {
                await ApplyLocale(next.Lang);
                await Loc.Preload();
            }
            SettingsChanged?.Invoke(next);
        }

        /// <summary>Opens (or returns the already open) story case.</summary>
        public async Awaitable<CaseController> OpenCase(string caseId, CancellationToken ct)
        {
            if (ActiveCase != null && ActiveCase.Data.Id == caseId) return ActiveCase;
            CloseCase();
            var data = await Cases.Load(caseId, ct);
            await Loc.Preload(caseId);
            ActiveCase = CaseController.Open(this, data);
            return ActiveCase;
        }

        public void CloseCase()
        {
            ActiveCase?.Dispose();
            ActiveCase = null;
        }

        /// <summary>The case to resume from the title's Continue button, if any.</summary>
        public string InProgressCaseId() =>
            Save.Current.Cases.Where(kv => kv.Value.Status == CaseProgressMapper.StatusName(CaseStatus.InProgress) && kv.Value.Cards.Count > 0)
                .Select(kv => kv.Key).FirstOrDefault();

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
