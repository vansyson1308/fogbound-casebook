using System;
using System.Collections.Generic;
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

        /// <summary>Purchases, entitlements and pack installs (set by the Bootstrapper).</summary>
        public Shop Shop { get; set; }

        /// <summary>One-shot effects; silent unless the Bootstrapper wires a catalog.</summary>
        public Sfx Sfx { get; set; } = Sfx.Silent;
        public SettingsData Settings => Save.Current.Settings;

        /// <summary>A pack still on stand-in art is hidden from sale and the case list (QA can show it via Remote Config).</summary>
        public bool ArtPending(string pack) =>
            Cases.PackArtPending(pack) && !Services.Config.Get(Fogbound.Services.RemoteKeys.ShowArtPending, Fogbound.Services.RemoteKeys.ShowArtPendingDefault);

        /// <summary>UTC clock (tests pin it to a date).</summary>
        public Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

        /// <summary>Today's Morning Edition date key (UTC day).</summary>
        public string TodayKey => DailyScheduler.DateKey(UtcNow());

        /// <summary>Today's mini + variant: Remote Config schedule when it names a shipped mini, else the date hash.</summary>
        public DailyPick TodayPick()
        {
            var schedule = DailyScheduler.ParseSchedule(Services.Config.Get(RemoteKeys.DailySchedule, RemoteKeys.DailyScheduleDefault));
            return DailyScheduler.Pick(UtcNow(), schedule, Cases.Minis.Select(m => m.Id).ToArray());
        }

        /// <summary>What achievements need to know about the shipped story cases.</summary>
        public ContentFacts ContentFacts()
        {
            var stories = Cases.Index.Select(e => Cases.Find(e.Id)).Where(c => c != null).ToArray();
            return new ContentFacts(
                stories.ToDictionary(c => c.Id, c => c.Par),
                stories.ToDictionary(c => c.Id, c => c.Variants.Count),
                stories.Sum(c => c.Scenes.SelectMany(s => s.Hotspots).Count(h => h.Kind == "inkwell")));
        }

        /// <summary>Live-AI calls made this app session (Interrogation budget).</summary>
        public int ActorCallsThisSession { get; set; }

        /// <summary>
        /// Typed questions reach an actor outside the written dialogue. False in the first release: they are matched on
        /// the device, nothing is sent, and no AI setting or consent sheet is shown.
        /// </summary>
        public bool LiveAi => Services.Ai.Enabled
                              && (!(Services.Ai is IRemoteActor) || Services.Config.Get(RemoteKeys.AiEnabled, RemoteKeys.AiEnabledDefault));

        /// <summary>Live questions left this session (0 = none).</summary>
        public int InterrogationsLeft => InterrogationBudget.Remaining(
            Services.Config.Get(RemoteKeys.InterrogationCap, RemoteKeys.InterrogationCapDefault),
            Services.Config.Get(RemoteKeys.InterrogationCapPerPack, RemoteKeys.InterrogationCapPerPackDefault),
            Save.Current.OwnedPacks.Count, ActorCallsThisSession);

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
            Services.Analytics.SetConsent(next.AnalyticsAllowed);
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

        private const string AccountStep = "account";

        /// <summary>Every place that holds something about the player, the device first (it always works).</summary>
        private static IReadOnlyList<DeletionStep> DeletionSteps(ServiceSet services)
        {
            var steps = new List<DeletionStep> { new DeletionStep("device", _ => services.Storage.DeleteAll()) };
            if (services.Ai is IRemoteActor remote) steps.Add(new DeletionStep("server", ct => remote.DeleteMyData(ct)));
            steps.Add(new DeletionStep("analytics", _ =>
            {
                services.Analytics.RequestDataDeletion();
                return Task.CompletedTask;
            }));
            if (services.Storage is ICloudCopy cloud)
            {
                steps.Add(new DeletionStep("cloud", _ => cloud.DeleteCloudCopy()));
                steps.Add(new DeletionStep(AccountStep, _ => cloud.DeleteAccount()));
            }
            return steps;
        }

        private static Task<DeletionReport> RunDeletion(ServiceSet services, DeletionTicket ticket, CancellationToken ct) =>
            DataDeletion.Run(ticket, DeletionSteps(services), AccountStep,
                t => services.Storage.Set(DeletionTicket.StorageKey, DeletionTicket.Store(t)), ct);

        /// <summary>
        /// "Delete my data". Places that cannot be reached now stay on a ticket that every later start tries again, and
        /// the report names them. The caller reloads the Boot scene afterwards (a fresh start).
        /// </summary>
        public async Task<DeletionReport> DeleteAllData()
        {
            CloseCase();
            // No copy of the old save may be uploaded again while the rest is being deleted.
            if (Services.Storage is ICloudCopy cloud) cloud.Paused = true;
            var steps = DeletionSteps(Services);
            var ticket = new DeletionTicket { RequestedAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Remaining = steps.Select(s => s.Id).ToArray() };
            var report = await RunDeletion(Services, ticket, CancellationToken.None);
            Save.Forget();
            Services.Analytics.SetConsent(false);
            // The sign-in token lives there: without it the account could never be deleted later.
            if (report.Complete) PlayerPrefs.DeleteAll();
            return report;
        }

        /// <summary>At boot, before the save is read: finishes an interrupted deletion as far as it can within the time limit.</summary>
        public static async Task ResumeDeletion(ServiceSet services, TimeSpan limit, CancellationToken ct)
        {
            var ticket = DeletionTicket.FromJson(await services.Storage.Get(DeletionTicket.StorageKey), DeletionSteps(services).Select(s => s.Id));
            if (ticket == null) return;
            if (services.Storage is ICloudCopy cloud) cloud.Paused = true;
            var run = RunDeletion(services, ticket, ct);
            await Task.WhenAny(run, Task.Delay(limit, ct));
        }

        /// <summary>Opens (or returns the already open) Morning Edition for <paramref name="pick"/>.</summary>
        public async Awaitable<CaseController> OpenDaily(DailyPick pick, CancellationToken ct)
        {
            if (ActiveCase != null && ActiveCase.IsDaily && ActiveCase.Daily.Date == pick.Date) return ActiveCase;
            CloseCase();
            var data = await Cases.Load(pick.MiniId, ct);
            await Loc.Preload(pick.MiniId);
            ActiveCase = CaseController.OpenDaily(this, data, pick);
            return ActiveCase;
        }

        public void CloseCase()
        {
            ActiveCase?.Dispose();
            ActiveCase = null;
        }

        /// <summary>Chapter 1, in order. Always free.</summary>
        public string[] FreeCases => Cases.Index.Where(e => !e.InPack).Select(e => e.Id).ToArray();

        /// <summary>The next free case without a verdict, or null once the free arc is complete.</summary>
        public string NextFreeCaseId() => Journey.Next(FreeCases, Save.Current);

        /// <summary>The case to resume from the title's Continue button, if any.</summary>
        public string InProgressCaseId() =>
            Save.Current.Cases.Where(kv => !kv.Key.StartsWith("me:") && Cases.Index.Any(e => e.Id == kv.Key) && Cases.IsLoaded(kv.Key)
                                           && Entitlements.OwnsPack(Save.Current, Cases.Index.First(e => e.Id == kv.Key).Pack)
                                           && kv.Value.Status == CaseProgressMapper.StatusName(CaseStatus.InProgress) && kv.Value.Cards.Count > 0)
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
