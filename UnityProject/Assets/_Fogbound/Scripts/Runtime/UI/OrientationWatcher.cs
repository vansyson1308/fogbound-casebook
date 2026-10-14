using System;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Shows the "Portrait" or "Landscape" layout of a screen from the aspect of its own rect, so it follows
    /// device rotation, desktop windows and the Device Simulator alike. Every screen prefab has both layouts.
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

        public void Refresh(Vector2 size)
        {
            if (size.x <= 0 || size.y <= 0) return;
            var isLandscape = Landscape(size);
            if (_landscape == isLandscape) return;
            _landscape = isLandscape;
            if (portrait != null) portrait.SetActive(!isLandscape);
            if (landscape != null) landscape.SetActive(isLandscape);
            Changed?.Invoke(isLandscape);
        }

        public static bool Landscape(Vector2 size) => size.x > size.y;
    }
}
