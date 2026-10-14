using UnityEngine;

namespace Fogbound.Runtime
{
    internal static class Atmosphere
    {
        /// <summary>Reads the player's Reduce motion setting through the owning screen (off before boot).</summary>
        public static bool ReduceMotion(Component c)
        {
            var screen = c.GetComponentInParent<ScreenBase>();
            var ctx = screen != null ? screen.Context : null;
            return ctx != null && ctx.Settings.ReduceMotion;
        }
    }
}
