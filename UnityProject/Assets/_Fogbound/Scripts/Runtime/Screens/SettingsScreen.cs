using System;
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

        public bool DeleteAsking => deletePanel != null && deletePanel.activeSelf;

        protected override void OnBound()
        {
            foreach (var choice in GetComponentsInChildren<SettingChoice>(true))
            {
                var c = choice;
                c.GetComponent<Button>().onClick.AddListener(() => _ = Choose(c.group, c.value));
            }
            foreach (var item in GetComponentsInChildren<MenuAction>(true))
            {
                if (item.action == BackAction) item.GetComponent<Button>().onClick.AddListener(Router.Pop);
                if (item.action == DeleteAction) item.GetComponent<Button>().onClick.AddListener(AskDelete);
            }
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
            try
            {
                await Context.UpdateSettings(s => SettingsRules.Apply(s, group, value));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void AskDelete()
        {
            deletePanel.SetActive(true);
            deletePanel.transform.SetAsLastSibling();
        }

        /// <summary>"Delete my data" (store account-deletion rules): wipe server logs, cloud copy, analytics, local save; restart.</summary>
        public async Awaitable DeleteEverything()
        {
            deleteConfirm.interactable = false;
            try
            {
                await Context.DeleteAllData();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            UnityEngine.SceneManagement.SceneManager.LoadScene("Boot");
        }

        public override bool OnBack()
        {
            if (DeleteAsking)
            {
                deletePanel.SetActive(false);
                return true;
            }
            return false;
        }

        private void Refresh(SettingsData settings)
        {
            // Interrogation budget (Steam live-AI cap): shown only when a cap is configured.
            var left = Context.InterrogationsLeft;
            foreach (var t in GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (t.name != "Budget") continue;
                t.gameObject.SetActive(left != int.MaxValue);
                if (left != int.MaxValue) t.text = Context.Loc.UiFormat("ui.settings.budget", left);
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
