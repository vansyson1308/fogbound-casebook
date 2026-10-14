using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Fits this RectTransform to Screen.safeArea (notches, home indicator) and re-applies when the safe area,
    /// resolution or orientation changes. uGUI 2.0 has no built-in SafeArea, hence this component.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect _lastSafe;
        private Vector2Int _lastScreen;

        private void OnEnable() => ApplyFromScreen();

        private void Update()
        {
            if (Screen.safeArea != _lastSafe || Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
                ApplyFromScreen();
        }

        public void ApplyFromScreen() => Apply(Screen.safeArea, new Vector2Int(Screen.width, Screen.height));

        /// <summary>Applies an explicit safe rect (pixels) for a screen size — used by tests and the capture tool.</summary>
        public void Apply(Rect safe, Vector2Int screen)
        {
            _lastSafe = safe;
            _lastScreen = screen;
            if (screen.x <= 0 || screen.y <= 0) return;
            var (min, max) = Anchors(safe, screen);
            var rt = (RectTransform)transform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Normalised anchors for a safe rect, clamped to 0..1.</summary>
        public static (Vector2 min, Vector2 max) Anchors(Rect safe, Vector2Int screen)
        {
            var min = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            var max = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            return (Vector2.Max(Vector2.zero, min), Vector2.Min(Vector2.one, max));
        }
    }
}
