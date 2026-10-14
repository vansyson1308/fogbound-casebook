using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Orientation-specific anchors for one widget tree. DECISION: data-heavy screens (case, suspect, accusation,
    /// verdict) keep a single set of widgets and re-anchor regions on rotation instead of duplicating whole layouts,
    /// so presenters bind each widget once. The <see cref="OrientationWatcher"/> on the screen root drives it.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class AdaptiveRect : MonoBehaviour
    {
        public Vector2 portraitMin = Vector2.zero;
        public Vector2 portraitMax = Vector2.one;
        public Vector2 landscapeMin = Vector2.zero;
        public Vector2 landscapeMax = Vector2.one;
        [Tooltip("Pixel insets (left, bottom, right, top) applied in both orientations.")]
        public Vector4 insets;
        public bool hideInPortrait;
        public bool hideInLandscape;

        public void Apply(bool landscape)
        {
            var rt = (RectTransform)transform;
            rt.anchorMin = landscape ? landscapeMin : portraitMin;
            rt.anchorMax = landscape ? landscapeMax : portraitMax;
            rt.offsetMin = new Vector2(insets.x, insets.y);
            rt.offsetMax = new Vector2(-insets.z, -insets.w);
            if (hideInPortrait || hideInLandscape) gameObject.SetActive(landscape ? !hideInLandscape : !hideInPortrait);
        }
    }
}
