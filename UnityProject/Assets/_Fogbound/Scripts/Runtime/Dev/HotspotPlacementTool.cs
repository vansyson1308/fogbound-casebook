#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Dev tool (Editor / development builds): drag a rectangle over the scene art to get its normalised hotspot
    /// shape {x,y,w,h} (origin top-left), logged and copied to the clipboard for content/cases/*.json.
    /// Toggle from the Editor menu Fogbound/Hotspot Placement while in Play mode.
    /// </summary>
    public sealed class HotspotPlacementTool : MonoBehaviour
    {
        private SceneTab _tab;
        private RectTransform _box;
        private Vector2? _start;
        private bool _scrollWasEnabled;

        public string LastJson { get; private set; }

        private void Awake()
        {
            _tab = GetComponent<SceneTab>();
            var go = new GameObject("PlacementBox", typeof(RectTransform), typeof(Image)) { layer = 5 };
            _box = (RectTransform)go.transform;
            _box.SetParent(_tab.SceneRoot, false);
            _box.anchorMin = _box.anchorMax = Vector2.zero;
            _box.pivot = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(0.91f, 0.64f, 0.24f, 0.35f);
            img.raycastTarget = false;
            go.SetActive(false);
            _scrollWasEnabled = _tab.ScrollView.enabled;
            _tab.ScrollView.enabled = false; // dragging draws instead of panning
            Debug.Log("[hotspots] placement ON — drag over the scene art; the shape JSON is copied to the clipboard.");
        }

        private void OnDestroy()
        {
            if (_tab != null) _tab.ScrollView.enabled = _scrollWasEnabled;
            if (_box != null) Destroy(_box.gameObject);
            Debug.Log("[hotspots] placement OFF");
        }

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            var root = _tab.SceneRoot;
            var cam = root.GetComponentInParent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay ? null : root.GetComponentInParent<Canvas>().worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointer.position.ReadValue(), cam, out var local);
            var rect = root.rect;
            var p = new Vector2(Mathf.Clamp01((local.x - rect.xMin) / rect.width), Mathf.Clamp01((local.y - rect.yMin) / rect.height));

            if (pointer.press.wasPressedThisFrame) _start = p;
            if (_start.HasValue)
            {
                var min = Vector2.Min(_start.Value, p);
                var max = Vector2.Max(_start.Value, p);
                _box.gameObject.SetActive(true);
                _box.anchorMin = min;
                _box.anchorMax = max;
                _box.offsetMin = _box.offsetMax = Vector2.zero;
                _box.SetAsLastSibling();
                if (pointer.press.wasReleasedThisFrame)
                {
                    LastJson = ShapeJson(min, max);
                    GUIUtility.systemCopyBuffer = LastJson;
                    Debug.Log($"[hotspots] {_tab.CurrentSceneId}: {LastJson}");
                    _start = null;
                }
            }
        }

        /// <summary>Normalised shape with a top-left origin, as the case schema expects.</summary>
        public static string ShapeJson(Vector2 min, Vector2 max)
        {
            string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            return $"{{\"x\": {F(min.x)}, \"y\": {F(1f - max.y)}, \"w\": {F(max.x - min.x)}, \"h\": {F(max.y - min.y)}}}";
        }
    }
}
#endif
