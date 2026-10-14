using System;
using TMPro;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>A short message strip ("Thank you — this reply has been reported.").</summary>
    public sealed class Toast : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text text;
        [Tooltip("A bubble (Hattie) the toast must never share a band with; the toast moves above it.")]
        public RectTransform avoid;

        public const float Gap = 16f;

        private int _version;
        private Vector4 _lastLayout;

        public void Show(string message, float seconds = 2.5f)
        {
            text.text = message;
            panel.SetActive(true);
            transform.SetAsLastSibling();
            StackAboveAvoided();
            _ = HideLater(++_version, seconds);
        }

        /// <summary>Re-stacks a visible toast after the avoided bubble opened or moved.</summary>
        public void Restack()
        {
            if (panel == null || !panel.activeSelf) return;
            transform.SetAsLastSibling();
            StackAboveAvoided();
        }

        /// <summary>
        /// Vertical shift that moves a toast spanning [bottom, top] clear above a bubble spanning [avoidBottom, avoidTop],
        /// clamped to the container top; 0 when they don't overlap. If there is no room above, the toast goes below the
        /// bubble instead (never the same band).
        /// </summary>
        public static float Shift(float bottom, float top, float avoidBottom, float avoidTop, float containerTop, float containerBottom, float gap = Gap)
        {
            if (bottom >= avoidTop + gap || top <= avoidBottom - gap) return 0f;
            var up = avoidTop + gap - bottom;
            if (top + up <= containerTop) return up;
            var down = avoidBottom - gap - top;
            return bottom + down >= containerBottom ? down : up;
        }

        // Orientation changes re-anchor the bubble (AdaptiveRect): re-stack a visible toast when the layout moved.
        private void LateUpdate()
        {
            if (panel == null || !panel.activeSelf || avoid == null || transform.parent == null) return;
            var parent = ((RectTransform)transform.parent).rect;
            var a = avoid.rect;
            var layout = new Vector4(parent.width, parent.height, a.height, avoid.anchoredPosition.y + (avoid.gameObject.activeInHierarchy ? 0 : 1e6f));
            if (layout == _lastLayout) return;
            _lastLayout = layout;
            StackAboveAvoided();
        }

        private void StackAboveAvoided()
        {
            var holder = (RectTransform)transform;
            holder.anchoredPosition = Vector2.zero;
            if (avoid == null || !avoid.gameObject.activeInHierarchy || holder.parent == null) return;
            Canvas.ForceUpdateCanvases();
            var parent = (RectTransform)holder.parent;
            var (bottom, top) = VerticalSpan((RectTransform)panel.transform, parent);
            var (avoidBottom, avoidTop) = VerticalSpan(avoid, parent);
            var shift = Shift(bottom, top, avoidBottom, avoidTop, parent.rect.yMax, parent.rect.yMin);
            holder.anchoredPosition = new Vector2(0, shift);
        }

        private static (float bottom, float top) VerticalSpan(RectTransform rt, RectTransform space)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var b = space.InverseTransformPoint(corners[0]).y;
            var t = space.InverseTransformPoint(corners[1]).y;
            return (b, t);
        }

        private async Awaitable HideLater(int version, float seconds)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(seconds, destroyCancellationToken);
                if (version == _version) panel.SetActive(false);
            }
            catch (OperationCanceledException)
            {
                // Screen closed.
            }
        }
    }
}
