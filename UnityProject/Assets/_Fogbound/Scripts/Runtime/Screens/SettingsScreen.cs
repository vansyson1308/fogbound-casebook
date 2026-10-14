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

        protected override void OnBound()
        {
            foreach (var choice in GetComponentsInChildren<SettingChoice>(true))
            {
                var c = choice;
                c.GetComponent<Button>().onClick.AddListener(() => _ = Choose(c.group, c.value));
            }
            foreach (var item in GetComponentsInChildren<MenuAction>(true))
                if (item.action == BackAction) item.GetComponent<Button>().onClick.AddListener(Router.Pop);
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

        private void Refresh(SettingsData settings)
        {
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
