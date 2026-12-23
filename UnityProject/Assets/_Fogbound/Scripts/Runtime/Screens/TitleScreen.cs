using System;
using System.Linq;
using Fogbound.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Title: Continue / Cases / Morning Edition / Office (the Study) / Settings.</summary>
    public sealed class TitleScreen : ScreenBase
    {
        public const string Continue = "continue";
        public const string Cases = "cases";
        public const string Morning = "morning";
        public const string Office = "office";
        public const string Settings = "settings";
        public const string Language = "language";
        private const float RowGap = 12f;

        [SerializeField] private ScreenBase settingsScreen;
        [Tooltip("'Coming soon' note shown when a stub button is pressed.")]
        [SerializeField] private GameObject comingSoon;
        [SerializeField] private float noticeSeconds = 2f;

        protected override void OnBound()
        {
            foreach (var item in GetComponentsInChildren<MenuAction>(true))
            {
                var action = item.action;
                item.GetComponent<UnityEngine.UI.Button>().onClick.AddListener(() => Handle(action));
            }
            if (comingSoon != null) comingSoon.SetActive(false);
            AddLanguageButtons();
            Context.SettingsChanged += OnSettings;
            Context.Shop.Changed += OnShop;
        }

        private void OnDestroy()
        {
            if (Context == null) return;
            Context.SettingsChanged -= OnSettings;
            Context.Shop.Changed -= OnShop;
        }

        private void OnSettings(SettingsData settings) => Refresh();

        // A pack is loaded after the title appears: a case in progress there can be continued only then.
        private void OnShop(string productId) => Refresh();

        public override void Show()
        {
            base.Show();
            if (Context == null) return;
            Refresh();
            AskStatistics();
        }

        /// <summary>The first button always says what it does: carry on, begin, or open the next free case.</summary>
        private void Refresh()
        {
            var key = Context.InProgressCaseId() != null ? "ui.title.continue"
                : Context.NextFreeCaseId() is not { } next ? "ui.title.cases"
                : next == Context.FreeCases[0] ? "ui.title.begin" : "ui.title.next";
            foreach (var item in GetComponentsInChildren<MenuAction>(true))
            {
                if (item.action == Continue) item.GetComponentInChildren<LocalizedText>(true).SetKey(key);
                // Nothing to continue and no free case left: "Cases" is already there below.
                if (item.action == Continue) item.gameObject.SetActive(key != "ui.title.cases");
                if (item.action == Language) item.GetComponentInChildren<TMPro.TMP_Text>(true).text = Context.Loc.Ui("ui.settings.lang." + Other);
            }
        }

        private string Other => Context.Settings.Lang == "vi" ? "en" : "vi";

        /// <summary>
        /// One tap to the other language, on the first screen (in both layouts). It shares the row of Settings: a sixth
        /// row would run off the bottom of a phone held sideways.
        /// </summary>
        private void AddLanguageButtons()
        {
            foreach (var settings in GetComponentsInChildren<MenuAction>(true).Where(m => m.action == Settings).ToArray())
            {
                var menu = settings.transform.parent;
                var row = new GameObject("SettingsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                row.transform.SetParent(menu, false);
                row.transform.SetSiblingIndex(settings.transform.GetSiblingIndex());
                var across = row.GetComponent<HorizontalLayoutGroup>();
                across.spacing = RowGap;
                across.childControlWidth = across.childControlHeight = across.childForceExpandWidth = true;
                across.childForceExpandHeight = false;
                // Five rows of 110 have to fit the 602 units of the smallest landscape phone.
                if (menu.TryGetComponent<VerticalLayoutGroup>(out var column)) column.spacing = RowGap;
                settings.transform.SetParent(row.transform, false);
                var b = Instantiate(settings, row.transform, false);
                b.name = b.action = Language;
                b.GetComponentInChildren<LocalizedText>(true).key = "";
                var button = b.GetComponent<UnityEngine.UI.Button>();
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => _ = SwitchLanguage());
            }
        }

        private async Awaitable SwitchLanguage()
        {
            try
            {
                var other = Other;
                await Context.UpdateSettings(s => s with { Lang = other });
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>
        /// Asked once, before anything is sent. Both answers look the same, and leaving is a no. A build that sends
        /// nothing does not ask.
        /// </summary>
        private void AskStatistics()
        {
            if (Context.Settings.AnalyticsAsked || !Context.Services.Analytics.AsksConsent || Question != null) return;
            var url = Context.Services.Build.PrivacyUrl;
            Ask(new DialogText
            {
                Body = Context.Loc.Ui("ui.stats.title") + "\n\n" + Context.Loc.Ui("ui.stats.body"),
                Yes = Context.Loc.Ui("ui.stats.yes"), No = Context.Loc.Ui("ui.stats.no"), Neutral = true, Tall = true,
                Link = url.Length > 0 ? Context.Loc.Ui("ui.stats.policy") : null, OnLink = () => Application.OpenURL(url),
            }, yes => _ = AnswerStatistics(yes));
        }

        private async Awaitable AnswerStatistics(bool yes)
        {
            try
            {
                await Context.UpdateSettings(s => SettingsRules.Apply(s, SettingsRules.Analytics, yes ? SettingsRules.On : SettingsRules.Off));
                if (yes) Context.Services.Analytics.Event("app_open", new System.Collections.Generic.Dictionary<string, object> { ["first"] = true, ["lang"] = Context.Settings.Lang });
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void Handle(string action)
        {
            switch (action)
            {
                case Settings:
                    Router.Push(settingsScreen);
                    break;
                case Cases:
                    Router.Push(Context.Screens.caseSelect);
                    break;
                case Continue:
                    _ = ContinueCase();
                    break;
                case Morning:
                    Router.Push(Context.Screens.morningEdition);
                    break;
                case Office:
                    Router.Push(Context.Screens.study);
                    break;
                default:
                    Debug.LogWarning($"[title] unknown action '{action}'");
                    break;
            }
        }

        /// <summary>Resumes the case in progress, or opens the next free case.</summary>
        private async Awaitable ContinueCase()
        {
            var caseId = Context.InProgressCaseId();
            if (caseId == null)
            {
                if (Context.NextFreeCaseId() is { } next) await OpenStory(next);
                else Router.Push(Context.Screens.caseSelect);
                return;
            }
            try
            {
                await Context.OpenCase(caseId, destroyCancellationToken);
                Router.Push(Context.Screens.caseScreen);
            }
            catch (OperationCanceledException)
            {
                // Title closed while loading.
            }
        }

        private async Awaitable ShowComingSoon()
        {
            if (comingSoon == null) return;
            comingSoon.SetActive(true);
            try
            {
                await Awaitable.WaitForSecondsAsync(noticeSeconds, destroyCancellationToken);
                comingSoon.SetActive(false);
            }
            catch (OperationCanceledException)
            {
                // Screen closed before the note expired.
            }
        }

        // The title is the root screen: Back does nothing (the OS handles quitting).
        public override bool OnBack() => true;
    }
}
