using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace Fogbound.Runtime
{
    /// <summary>
    /// The crime scene panorama (1536×1024): portrait fills the height and pans sideways (pinch/wheel zoom up to 2×),
    /// landscape shows it whole. Hotspots come from JSON rects; tapping opens a close-up with "Add to Casebook".
    /// </summary>
    public sealed class SceneTab : MonoBehaviour
    {
        public const float SceneAspect = 1.5f;
        public const float MaxZoom = 2f;
        public const float SparkleAfterSeconds = 45f;

        [SerializeField] private ScrollRect scroll;
        [SerializeField] private RectTransform viewport;
        [SerializeField] private RectTransform sceneRoot;
        [SerializeField] private Image sceneImage;
        [SerializeField] private Button hotspotTemplate;
        [SerializeField] private RectTransform sceneButtons;
        [SerializeField] private Button sceneButtonTemplate;
        [SerializeField] private TMP_Text clues;
        [SerializeField] private Button listButton;
        [SerializeField] private RectTransform sparkle;

        [Header("Close-up")]
        [SerializeField] private GameObject closeUp;
        [SerializeField] private Image closeIcon;
        [SerializeField] private TMP_Text closeText;
        [SerializeField] private Button addButton;
        [SerializeField] private TMP_Text addLabel;
        [SerializeField] private Button closeButton;

        [Header("Clue list (accessibility)")]
        [SerializeField] private GameObject listPanel;
        [SerializeField] private RectTransform listContent;
        [SerializeField] private Button listItemTemplate;
        [SerializeField] private Button listClose;

        private CaseScreen _screen;
        private GameContext _ctx;
        private int _sceneIndex;
        private float _zoom = 1f;
        private float _idle;
        private Vector2 _lastViewport;
        private string _openHotspot;
        private readonly Dictionary<string, Button> _hotspots = new Dictionary<string, Button>();

        private CaseController Case => _screen.Case;

        public RectTransform SceneRoot => sceneRoot;
        public ScrollRect ScrollView => scroll;
        public string CurrentSceneId => Data.Scenes[_sceneIndex].Id;
        private CaseData Data => Case.Data;

        public void Bind(CaseScreen screen, GameContext ctx)
        {
            _screen = screen;
            _ctx = ctx;
            closeButton.onClick.AddListener(CloseCloseUp);
            addButton.onClick.AddListener(AddOpenHotspot);
            listButton.onClick.AddListener(OpenList);
            listClose.onClick.AddListener(() => listPanel.SetActive(false));
            closeUp.SetActive(false);
            listPanel.SetActive(false);
            sparkle.gameObject.SetActive(false);
            UiList.Clear(sceneButtons, sceneButtonTemplate.gameObject);
            for (var i = 0; i < Data.Scenes.Count; i++)
            {
                var index = i;
                var b = UiList.Add(sceneButtonTemplate, sceneButtons, "scene_" + Data.Scenes[i].Id);
                b.GetComponentInChildren<TMP_Text>().text = _ctx.Loc.Get(Data.Id, StringKeys.SceneTitle(Data.Scenes[i].Id), Data.Scenes[i].Title);
                b.onClick.AddListener(() => ShowScene(index));
            }
            ShowScene(0);
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable() => EnhancedTouchSupport.Disable();

        public void ShowScene(int index)
        {
            _sceneIndex = Mathf.Clamp(index, 0, Data.Scenes.Count - 1);
            var scene = Data.Scenes[_sceneIndex];
            sceneImage.sprite = _ctx.Art.Get(scene.Art);
            for (var i = 0; i < sceneButtons.childCount; i++)
            {
                var child = sceneButtons.GetChild(i);
                if (child.gameObject == sceneButtonTemplate.gameObject) continue;
                var img = child.GetComponent<Image>();
                img.color = child.name == "scene_" + scene.Id ? _ctx.Theme.gaslight : _ctx.Theme.parchment;
            }
            BuildHotspots(scene);
            _zoom = 1f;
            _lastViewport = Vector2.zero;
            Refresh();
        }

        public void Refresh()
        {
            if (_screen == null) return;
            clues.text = _ctx.Loc.UiFormat("ui.scene.clues", CardCatalog.CluesFound(Data, Case.State), CardCatalog.CluesTotal(Data, Case.State.Variant));
            foreach (var kv in _hotspots)
            {
                var marker = kv.Value.transform.Find("Found");
                if (marker != null) marker.gameObject.SetActive(Case.State.VisitedHotspots.Contains(kv.Key));
            }
        }

        /// <summary>Hint tier 2: switch to the scene and mark the hotspot.</summary>
        public void Highlight(string sceneId, string hotspotId)
        {
            var index = Data.Scenes.ToList().FindIndex(s => s.Id == sceneId);
            if (index >= 0 && index != _sceneIndex) ShowScene(index);
            ShowSparkle(hotspotId);
            if (_hotspots.TryGetValue(hotspotId, out var b)) CenterOn((RectTransform)b.transform);
        }

        /// <summary>Taps a hotspot (also used by the clue list and tests).</summary>
        public void Tap(string hotspotId)
        {
            var scene = Data.Scenes.FirstOrDefault(s => s.Hotspots.Any(h => h.Id == hotspotId));
            if (scene == null) return;
            var h = scene.Hotspots.First(x => x.Id == hotspotId);
            _idle = 0;
            sparkle.gameObject.SetActive(false);
            _openHotspot = hotspotId;
            var v = Case.State.Variant;
            if (h.Kind == HotspotKinds.Flavour || h.Kind == HotspotKinds.Inkwell)
            {
                Case.Collect(hotspotId);
                if (h.Kind == HotspotKinds.Inkwell) Case.FoundInkwell(hotspotId);
                closeIcon.sprite = _ctx.Art.Get(OverlayFor(h, v));
                closeText.text = _ctx.Loc.Get(Data.Id, StringKeys.HotspotText(scene.Id, h.Id), h.Text ?? "");
                addButton.gameObject.SetActive(false);
            }
            else
            {
                var fact = h.Fact != null ? Data.Fact(h.Fact) : null;
                if (fact == null || !fact.Variants.Contains(v)) return;
                closeIcon.sprite = _ctx.Art.Get(fact.IconFor(v)) ?? _ctx.Art.Icon(fact.IconFor(v));
                closeText.text = _ctx.Loc.Get(Data.Id, StringKeys.FactText(fact, v), fact.TextFor(v));
                var known = Case.State.Knows(fact.Id);
                addButton.gameObject.SetActive(true);
                addButton.interactable = !known;
                addLabel.text = _ctx.Loc.Ui(known ? "ui.scene.added" : "ui.scene.add");
            }
            closeIcon.enabled = closeIcon.sprite != null;
            closeIcon.preserveAspect = true;
            closeUp.SetActive(true);
            closeUp.transform.SetAsLastSibling();
        }

        public void AddOpenHotspot()
        {
            if (_openHotspot == null) return;
            Case.Collect(_openHotspot);
            CloseCloseUp();
        }

        private void CloseCloseUp()
        {
            closeUp.SetActive(false);
            _openHotspot = null;
        }

        private void BuildHotspots(SceneData scene)
        {
            _hotspots.Clear();
            UiList.Clear(sceneRoot, sceneImage.gameObject, hotspotTemplate.gameObject, sparkle.gameObject);
            var v = Case.State.Variant;
            foreach (var h in scene.Hotspots)
            {
                if (h.Fact != null && !(Data.Fact(h.Fact)?.Variants.Contains(v) ?? false)) continue;
                var b = UiList.Add(hotspotTemplate, sceneRoot, h.Id);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = new Vector2((float)h.Shape.X, 1f - (float)(h.Shape.Y + h.Shape.H));
                rt.anchorMax = new Vector2((float)(h.Shape.X + h.Shape.W), 1f - (float)h.Shape.Y);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                b.gameObject.AddComponent<TutorialTarget>().id = h.Id;
                var overlay = b.transform.Find("Overlay").GetComponent<Image>();
                overlay.sprite = _ctx.Art.Get(OverlayFor(h, v));
                overlay.enabled = overlay.sprite != null;
                var id = h.Id;
                b.onClick.AddListener(() => Tap(id));
                _hotspots[h.Id] = b;
            }
            sparkle.SetAsLastSibling();
        }

        private static string OverlayFor(HotspotData h, string variant) =>
            h.OverlayByVariant != null ? PerVariant.Get(h.OverlayByVariant, variant) : h.Overlay;

        private void OpenList()
        {
            UiList.Clear(listContent, listItemTemplate.gameObject);
            var scene = Data.Scenes[_sceneIndex];
            var v = Case.State.Variant;
            foreach (var h in scene.Hotspots.Where(x => x.Kind == HotspotKinds.Evidence || x.Kind == HotspotKinds.Arc))
            {
                var fact = h.Fact != null ? Data.Fact(h.Fact) : null;
                if (fact == null || !fact.Variants.Contains(v)) continue;
                var item = UiList.Add(listItemTemplate, listContent, "list_" + h.Id);
                var known = Case.State.Knows(fact.Id);
                item.GetComponentInChildren<TMP_Text>().text = known
                    ? _ctx.Loc.Get(Data.Id, StringKeys.FactCard(fact, v), fact.CardFor(v))
                    : _ctx.Loc.Ui("ui.scene.unexamined");
                var id = h.Id;
                item.onClick.AddListener(() =>
                {
                    listPanel.SetActive(false);
                    Tap(id);
                });
            }
            listPanel.SetActive(true);
            listPanel.transform.SetAsLastSibling();
        }

        private void ShowSparkle(string hotspotId)
        {
            if (!_hotspots.TryGetValue(hotspotId, out var b)) return;
            var rt = (RectTransform)b.transform;
            sparkle.anchorMin = sparkle.anchorMax = (rt.anchorMin + rt.anchorMax) / 2f;
            sparkle.anchoredPosition = Vector2.zero;
            sparkle.gameObject.SetActive(true);
            sparkle.SetAsLastSibling();
        }

        private void CenterOn(RectTransform target)
        {
            var content = scroll.content.rect.width;
            var view = viewport.rect.width;
            if (content <= view) return;
            var x = (target.anchorMin.x + target.anchorMax.x) / 2f;
            scroll.horizontalNormalizedPosition = Mathf.Clamp01((x * content - view / 2f) / (content - view));
        }

        private void LateUpdate()
        {
            if (_screen == null) return;
            var size = viewport.rect.size;
            if (size != _lastViewport)
            {
                _lastViewport = size;
                Layout(size);
            }
            HandleZoom();
            _idle += Time.unscaledDeltaTime;
            if (_idle > SparkleAfterSeconds && !sparkle.gameObject.activeSelf)
            {
                var next = Data.Scenes[_sceneIndex].Hotspots.FirstOrDefault(h =>
                    h.Kind == HotspotKinds.Evidence && h.Fact != null && (Data.Fact(h.Fact)?.Variants.Contains(Case.State.Variant) ?? false) && !Case.State.Knows(h.Fact));
                if (next != null) ShowSparkle(next.Id);
                _idle = 0;
            }
            if (sparkle.gameObject.activeSelf && !_ctx.Settings.ReduceMotion)
                sparkle.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * 4f));
        }

        /// <summary>Portrait: fill the height and pan. Landscape: show the whole panorama.</summary>
        private void Layout(Vector2 view)
        {
            if (view.x <= 0 || view.y <= 0) return;
            var portrait = view.y > view.x / SceneAspect;
            var height = portrait ? view.y : Mathf.Min(view.y, view.x / SceneAspect);
            height *= _zoom;
            sceneRoot.sizeDelta = new Vector2(height * SceneAspect, height);
            scroll.horizontal = sceneRoot.sizeDelta.x > view.x + 1;
            scroll.vertical = sceneRoot.sizeDelta.y > view.y + 1;
        }

        private void HandleZoom()
        {
            var factor = 1f;
            if (Touch.activeTouches.Count == 2)
            {
                var a = Touch.activeTouches[0];
                var b = Touch.activeTouches[1];
                var now = Vector2.Distance(a.screenPosition, b.screenPosition);
                var before = Vector2.Distance(a.screenPosition - a.delta, b.screenPosition - b.delta);
                if (before > 1f) factor = now / before;
            }
            else if (Mouse.current != null && Mouse.current.scroll.ReadValue().y != 0 && RectTransformUtility.RectangleContainsScreenPoint(viewport, Mouse.current.position.ReadValue()))
            {
                factor = Mouse.current.scroll.ReadValue().y > 0 ? 1.1f : 1f / 1.1f;
            }
            if (Mathf.Approximately(factor, 1f)) return;
            _zoom = Mathf.Clamp(_zoom * factor, 1f, MaxZoom);
            Layout(viewport.rect.size);
        }
    }
}
