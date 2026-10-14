using System;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Shows the "Portrait" or "Landscape" layout of a screen from the aspect of its own rect, so it follows
    /// device rotation, desktop windows and the Device Simulator alike. Screens either swap two layouts or
    /// re-anchor <see cref="AdaptiveRect"/>s in a single layout (both are applied here).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class OrientationWatcher : MonoBehaviour
    {
        public GameObject portrait;
        public GameObject landscape;

        private bool? _landscape;

        public bool IsLandscape => _landscape ?? false;

        public event Action<bool> Changed;

        private void OnEnable() => Refresh();

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled) Refresh();
        }

        public void Refresh() => Refresh(((RectTransform)transform).rect.size);

        /// <summary>Re-applies the current orientation even if it did not change (after widgets are added).</summary>
        public void Reapply()
        {
            var current = _landscape;
            _landscape = null;
            if (current.HasValue) Refresh(current.Value ? new Vector2(2, 1) : new Vector2(1, 2));
            else Refresh();
        }

        public void Refresh(Vector2 size)
        {
            if (size.x <= 0 || size.y <= 0) return;
            var isLandscape = Landscape(size);
            if (_landscape == isLandscape) return;
            _landscape = isLandscape;
            if (portrait != null) portrait.SetActive(!isLandscape);
            if (landscape != null) landscape.SetActive(isLandscape);
            foreach (var r in GetComponentsInChildren<AdaptiveRect>(true)) r.Apply(isLandscape);
            Changed?.Invoke(isLandscape);
        }

        public static bool Landscape(Vector2 size) => size.x > size.y;
    }
}
