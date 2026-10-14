using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>One option of a settings group (see Core SettingsRules), e.g. group "textSize", value "L".</summary>
    [RequireComponent(typeof(Button))]
    public sealed class SettingChoice : MonoBehaviour
    {
        public string group = "";
        public string value = "";
        [Tooltip("Background tinted gaslight when selected, mist otherwise.")]
        public ThemedImage background;
    }
}
