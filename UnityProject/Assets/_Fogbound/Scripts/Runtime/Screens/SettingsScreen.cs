using System;
using System.Linq;
using Fogbound.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Text size, reduce motion, Hattie's hunches, easy-read font, language. Rules live in Core SettingsRules.</summary>
    public sealed class SettingsScreen : ScreenBase
    {
        public const string BackAction = "back";
        public const string DeleteAction = "deleteData";

        [SerializeField] private GameObject deletePanel;
        [SerializeField] private Button deleteConfirm;
        [SerializeField] private Button deleteCancel;

        /// <summary>The confirmation card every <see cref="Dialog"/> is made from.</summary>
        public GameObject DialogTemplate => deletePanel;

        public bool DeleteAsking => deletePanel != null && deletePanel.activeSelf;

        /// <summary>From the player's yes until the restart nothing here can be left or changed.</summary>
        private bool _deleting;

        protected override void OnBound()
        {
            foreach (var choice in GetComponentsInChildren<SettingChoice>(true))
            {
                var c = choice;
                c.GetComponent<Button>().onClick.AddListener(() => _ = Choose(c.group, c.value));
            }
            foreach (var item in GetComponentsInChildren<MenuAction>(true))
            {
                if (item.action == BackAction) item.GetComponent<Button>().onClick.AddListener(() =>
                {
                    if (!_deleting) Router.Pop();
                });
                if (item.action == DeleteAction) item.GetComponent<Button>().onClick.AddListener(AskDelete);
            }
            AddLinks();
            deletePanel.SetActive(false);
            deleteCancel.onClick.AddListener(() => deletePanel.SetActive(false));
            deleteConfirm.onClick.AddListener(() => _ = DeleteEverything());
            Context.SettingsChanged += Refresh;
            Refresh(Context.Settings);
        }

        private void OnDestroy()
        {
            if (Context != null) Context.SettingsChanged -= Refresh;
        }

        private async Awaitable Choose(string group, string value)
        {
            if (_deleting) return;
            try
            {
                await Context.UpdateSettings(s => SettingsRules.Apply(s, group, value));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        /// <summary>Rows the prefab does not have: player code, privacy policy, help, licences (in both layouts).</summary>
        private void AddLinks()
        {
            var build = Context.Services.Build;
            foreach (var delete in GetComponentsInChildren<MenuAction>(true).Where(m => m.action == DeleteAction).ToArray())
            {
                var column = delete.transform.parent;
                Link(delete, "Privacy policy", "ui.settings.policy", build.PrivacyUrl);
                Link(delete, "Help", "ui.settings.help", build.SupportUrl);
                Row(delete, "Licences", "ui.settings.licences", () => Ask(new DialogText
                {
                    Body = Context.Loc.Ui("ui.settings.licencesBody"), Yes = Context.Loc.Ui("ui.common.close"), Tall = true,
                }, null));
                var privacy = column.Find("Privacy");
                if (privacy == null) continue;
                var code = Instantiate(privacy, column, false);
                code.name = "PlayerCode";
                code.GetComponent<LocalizedText>().key = "";
                code.SetAsLastSibling();
            }
        }

        private void Link(MenuAction template, string rowName, string key, string url)
        {
            if (url.Length > 0) Row(template, rowName, key, () => Application.OpenURL(url));
        }

        private static void Row(MenuAction template, string rowName, string key, Action action)
        {
            var row = Instantiate(template, template.transform.parent, false);
            row.name = rowName;
            row.action = "";
            row.GetComponentInChildren<LocalizedText>(true).SetKey(key);
            row.transform.SetSiblingIndex(template.transform.GetSiblingIndex());
            var b = row.GetComponent<Button>();
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => action());
        }

        private void AskDelete()
        {
            deletePanel.SetActive(true);
            deletePanel.transform.SetAsLastSibling();
        }

        /// <summary>
        /// "Delete my data" (store account-deletion rules): device, cloud copy, statistics, account. Says honestly what
        /// could not be reached yet, then starts the game afresh.
        /// </summary>
        public async Awaitable DeleteEverything()
        {
            if (_deleting) return;
            _deleting = true;
            deleteConfirm.interactable = deleteCancel.interactable = false;
            var label = deleteConfirm.GetComponentInChildren<LocalizedText>(true);
            if (label != null) label.SetKey("ui.settings.deleting");
            var context = Context;
            var code = Context.Services.Player.Id;
            var body = Context.Loc.Ui("ui.settings.deleteFailed");
            try
            {
                var report = await Context.DeleteAllData();
                body = report.Complete
                    ? Context.Loc.Ui("ui.settings.deleteDone")
                    : Context.Loc.UiFormat("ui.settings.deletePending", string.Join(", ", report.Remaining.Select(id => Context.Loc.Ui("ui.settings.deletePart." + id))));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            if (this == null)
            {
                Restart(context);
                return;
            }
            deletePanel.SetActive(false);
            Ask(new DialogText
            {
                // The code disappears with the account, so this is the last chance to note it.
                Body = body + "\n\n" + Context.Loc.UiFormat("ui.settings.deleteBoard", code), Yes = Context.Loc.Ui("ui.common.close"), Tall = true,
            }, _ => Restart(context));
        }

        private static void Restart(GameContext context)
        {
            // The deleted account must not be reused: real services sign in again as somebody new.
            if (context.Services.Storage is Services.ICloudCopy) Services.ServiceLocator.Uninstall();
            UnityEngine.SceneManagement.SceneManager.LoadScene("Boot");
        }

        public override bool OnBack()
        {
            if (_deleting) return true;
            if (DeleteAsking)
            {
                deletePanel.SetActive(false);
                return true;
            }
            return false;
        }

        private void Refresh(SettingsData settings)
        {
            // Only a build with live answers has an AI switch and a question budget.
            var live = Context.LiveAi;
            foreach (var choice in GetComponentsInChildren<SettingChoice>(true).Where(c => c.group == SettingsRules.AiReplies))
                choice.transform.parent.parent.gameObject.SetActive(live);
            foreach (var t in GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (t.name == "PlayerCode") t.text = Context.Loc.UiFormat("ui.settings.playerCode", Context.Services.Player.Id);
                if (t.name != "Budget") continue;
                t.gameObject.SetActive(live && Context.Services.Ai is Services.IRemoteActor);
                t.text = Context.Loc.UiFormat("ui.settings.budget", Context.InterrogationsLeft);
            }
            foreach (var choice in GetComponentsInChildren<SettingChoice>(true))
            {
                if (choice.background == null) continue;
                var selected = SettingsRules.Selected(settings, choice.group) == choice.value;
                choice.background.color = selected ? PaletteToken.Gaslight : PaletteToken.Mist;
                choice.background.Apply(Context.Theme);
            }
        }
    }
}
