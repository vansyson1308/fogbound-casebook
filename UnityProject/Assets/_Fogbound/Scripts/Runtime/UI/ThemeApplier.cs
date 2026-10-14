using Fogbound.Core;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>Re-themes every ThemedText/ThemedImage under a root (screens on open and on settings change).</summary>
    public static class ThemeApplier
    {
        public static void Apply(GameObject root, FogboundTheme theme, SettingsData settings)
        {
            foreach (var t in root.GetComponentsInChildren<ThemedText>(true)) t.Apply(theme, settings);
            foreach (var i in root.GetComponentsInChildren<ThemedImage>(true)) i.Apply(theme);
        }
    }
}
