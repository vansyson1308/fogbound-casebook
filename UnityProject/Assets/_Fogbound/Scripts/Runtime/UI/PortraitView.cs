using System;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Suspect portrait behind the glass of its card frame: a 150 ms crossfade between expressions (instant with Reduce
    /// motion), clipped to the frame's inner opening, with the Pressure cracks on the glass.
    /// DECISION: the opening ("Window"), the fit and the cracks are built here in code. Prefabs saved before M7 get them
    /// at runtime; M1ScreenBuilder calls <see cref="Build"/> too, so a rebuilt prefab has the same tree.
    /// </summary>
    public sealed class PortraitView : MonoBehaviour
    {
        public const int MaxCracks = 3;
        /// <summary>Overlay art per Pressure state: ui_portrait_crack_1..3 (batch B13).</summary>
        public const string CrackArtId = "ui_portrait_crack_";
        private const float PortraitAspect = 768f / 1152f;

        public Image front;
        public Image back;
        public float fadeSeconds = 0.15f;
        [Tooltip("The 9-sliced card edge. Optional: found as the child \"Edge\".")]
        public Image edge;
        [Tooltip("Clips the portrait to the frame's opening. Optional: created when missing.")]
        public RectTransform window;

        private int _version;
        private GlassCracks _glass;
        private Image _crackArt;

        /// <summary>Cracks showing, 0..3.</summary>
        public int CrackLevel { get; private set; }

        /// <summary>True when the current state is drawn by the B13 overlay instead of the procedural hairlines.</summary>
        public bool CracksFromArt => _crackArt != null && _crackArt.enabled;

        /// <summary>Procedural hairlines on the glass now (0 when the overlay art draws them).</summary>
        public int Hairlines => _glass != null && _glass.enabled ? _glass.Level : 0;

        // Only re-fits: Unity forbids re-parenting children while this object is being activated, so the window itself is
        // created by the first Show/ShowCracks (or saved in the prefab).
        private void OnEnable()
        {
            if (window != null) Layout();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (window != null && isActiveAndEnabled) Layout();
        }

        /// <summary>Creates the clipping window around Back and Front if the prefab has none, then lays everything out.</summary>
        public void Build()
        {
            if (front == null || back == null) return;
            if (edge == null)
            {
                var found = transform.Find("Edge");
                if (found != null) edge = found.GetComponent<Image>();
            }
            if (window == null)
            {
                window = Child("Window", transform, typeof(RectMask2D));
                window.SetSiblingIndex(back.transform.GetSiblingIndex()); // over the vignette, under the card edge
                back.transform.SetParent(window, false);
                front.transform.SetParent(window, false);
            }
        }

        /// <summary>Window = the frame's inner rect; portraits stand on its bottom edge, exactly as tall as the window.</summary>
        public void Layout()
        {
            Build();
            if (window == null) return;
            var inset = FrameInset(edge);
            window.anchorMin = Vector2.zero;
            window.anchorMax = Vector2.one;
            window.offsetMin = new Vector2(inset.x, inset.y);
            window.offsetMax = new Vector2(-inset.z, -inset.w);
            FitByHeight(back);
            FitByHeight(front);
            if (_crackArt != null) CoverFromTopRight(_crackArt);
        }

        /// <summary>Drawn border thickness of a 9-sliced frame (left, bottom, right, top) in canvas units.</summary>
        public static Vector4 FrameInset(Image frame)
        {
            if (frame == null || frame.sprite == null || frame.type != Image.Type.Sliced) return Vector4.zero;
            return frame.sprite.border / Mathf.Max(0.01f, frame.pixelsPerUnit * frame.pixelsPerUnitMultiplier);
        }

        /// <summary>
        /// Every portrait is 768×1152 with the head starting about 8 % below the top and the body cut by the bottom edge
        /// (measured on all 36 Chapter 1 files: neutral 7.9–8.0 %, expressions 4.5–8.2 %). Window height = sprite height
        /// therefore gives the 8 % headroom, and one scale for all expressions keeps the crossfade from jumping.
        /// </summary>
        private void FitByHeight(Image image)
        {
            var height = window.rect.height;
            var sprite = image.sprite;
            var aspect = sprite != null && sprite.rect.height > 0 ? sprite.rect.width / sprite.rect.height : PortraitAspect;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(height * aspect, height);
        }

        /// <summary>The overlay pane keeps its proportions, covers the glass and stays pinned to the impact corner.</summary>
        private void CoverFromTopRight(Image image)
        {
            var size = window.rect.size;
            var sprite = image.sprite;
            var aspect = sprite != null && sprite.rect.height > 0 ? sprite.rect.width / sprite.rect.height : PortraitAspect;
            var width = Mathf.Max(size.x, size.y * aspect);
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.one;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(width, width / aspect);
        }

        /// <summary>
        /// Pressure on the glass: 0 = intact, 1..3 = one state each. <paramref name="art"/> is ui_portrait_crack_N; while
        /// it does not exist, 1..3 ink hairlines are drawn in the top-right corner, clear of the face.
        /// </summary>
        public void ShowCracks(int pressure, Sprite art, Color ink)
        {
            Build();
            if (window == null) return;
            CrackLevel = Mathf.Clamp(pressure, 0, MaxCracks);
            var useArt = CrackLevel > 0 && art != null;
            if (_glass == null && CrackLevel > 0 && !useArt)
            {
                var rt = Child("CrackGlass", window, typeof(CanvasRenderer), typeof(GlassCracks));
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                _glass = rt.GetComponent<GlassCracks>();
                _glass.raycastTarget = false;
            }
            if (_glass != null)
            {
                _glass.enabled = CrackLevel > 0 && !useArt;
                _glass.color = new Color(ink.r, ink.g, ink.b, GlassCracks.InkAlpha);
                _glass.Level = CrackLevel;
            }
            if (_crackArt == null && useArt)
            {
                _crackArt = Child("CrackArt", window, typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                _crackArt.raycastTarget = false;
            }
            if (_crackArt == null) return;
            _crackArt.enabled = useArt;
            if (!useArt) return;
            _crackArt.sprite = art;
            CoverFromTopRight(_crackArt);
        }

        private RectTransform Child(string childName, Transform parent, params Type[] components)
        {
            var go = new GameObject(childName, typeof(RectTransform)) { layer = gameObject.layer };
            go.transform.SetParent(parent, false);
            foreach (var c in components)
                if (go.GetComponent(c) == null) go.AddComponent(c);
            return (RectTransform)go.transform;
        }

        public void Show(Sprite sprite, bool reduceMotion)
        {
            if (sprite == null || front.sprite == sprite) return;
            if (reduceMotion || front.sprite == null || !isActiveAndEnabled)
            {
                _version++; // a fade still running must not touch the new face
                front.sprite = sprite;
                front.color = Color.white;
                back.enabled = false;
                Layout();
                return;
            }
            back.sprite = front.sprite;
            back.enabled = true;
            back.color = Color.white;
            front.sprite = sprite;
            Layout();
            _ = Fade(++_version);
        }

        private async Awaitable Fade(int version)
        {
            try
            {
                for (var t = 0f; t < fadeSeconds && version == _version; t += Time.unscaledDeltaTime)
                {
                    var k = Mathf.Clamp01(t / fadeSeconds);
                    front.color = new Color(1, 1, 1, k);
                    back.color = new Color(1, 1, 1, 1 - k);
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                }
                if (version != _version) return;
                front.color = Color.white;
                back.enabled = false;
            }
            catch (OperationCanceledException)
            {
                // Portrait destroyed mid-fade.
            }
        }
    }

    /// <summary>
    /// Procedural stand-in for ui_portrait_crack_1..3: thin dark hairlines with a white glint, running from the top-right
    /// corner of the glass. Only ever added from code by <see cref="PortraitView"/> (never saved in a prefab).
    /// </summary>
    public sealed class GlassCracks : MaskableGraphic
    {
        public const float InkAlpha = 0.7f;
        private const float InkWidth = 2f;
        private const float GlintWidth = 1f;
        private const float Feather = 0.75f;
        private static readonly Color Glint = new Color(1f, 1f, 1f, 0.55f);

        /// <summary>
        /// One crack per Pressure point: polylines from the top-right corner, x = distance to the left, y = distance
        /// down, both in fractions of the glass HEIGHT (the portrait is fitted by height, so the clearance to the face is
        /// the same on every device). Checked against the alpha of all 36 Chapter 1 portraits at the narrowest supported
        /// window (aspect 0.67): no crack touches a painted pixel.
        /// </summary>
        public static readonly Vector2[][][] Cracks =
        {
            new[]
            {
                new[] { new Vector2(0, 0), new Vector2(0.040f, 0.034f), new Vector2(0.066f, 0.078f), new Vector2(0.112f, 0.106f) },
                new[] { new Vector2(0.066f, 0.078f), new Vector2(0.074f, 0.112f) },
            },
            new[]
            {
                new[] { new Vector2(0, 0), new Vector2(0.014f, 0.060f), new Vector2(0.040f, 0.118f), new Vector2(0.044f, 0.176f), new Vector2(0.072f, 0.222f) },
                new[] { new Vector2(0.040f, 0.118f), new Vector2(0.018f, 0.150f) },
            },
            new[]
            {
                new[] { new Vector2(0, 0), new Vector2(0.066f, 0.014f), new Vector2(0.122f, 0.036f), new Vector2(0.186f, 0.040f) },
                new[] { new Vector2(0.122f, 0.036f), new Vector2(0.140f, 0.066f) },
                new[] { new Vector2(0.040f, 0.034f), new Vector2(0.066f, 0.014f) },
            },
        };

        private int _level;

        public int Level
        {
            get => _level;
            set
            {
                if (_level == value) return;
                _level = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            var corner = new Vector2(r.xMax, r.yMax);
            for (var i = 0; i < Mathf.Min(_level, Cracks.Length); i++)
            {
                foreach (var line in Cracks[i])
                {
                    Stroke(vh, line, corner, r.height, new Vector2(1.1f, 1.1f), GlintWidth, Glint);
                    Stroke(vh, line, corner, r.height, Vector2.zero, InkWidth, color);
                }
            }
        }

        /// <summary>A polyline as one strip of soft-edged quads, tapering to half width at the tip.</summary>
        private static void Stroke(VertexHelper vh, Vector2[] line, Vector2 corner, float height, Vector2 offset, float width, Color c)
        {
            var clear = new Color(c.r, c.g, c.b, 0f);
            var first = vh.currentVertCount;
            for (var i = 0; i < line.Length; i++)
            {
                var before = Point(line[Mathf.Max(0, i - 1)], corner, height);
                var after = Point(line[Mathf.Min(line.Length - 1, i + 1)], corner, height);
                var along = (after - before).normalized;
                var side = new Vector2(-along.y, along.x);
                var p = Point(line[i], corner, height) + offset;
                var half = 0.5f * width * Mathf.Lerp(1f, 0.5f, i / (float)(line.Length - 1));
                vh.AddVert(p - side * (half + Feather), clear, Vector4.zero);
                vh.AddVert(p - side * half, c, Vector4.zero);
                vh.AddVert(p + side * half, c, Vector4.zero);
                vh.AddVert(p + side * (half + Feather), clear, Vector4.zero);
                if (i == 0) continue;
                var b = first + i * 4;
                var a = b - 4;
                for (var k = 0; k < 3; k++)
                {
                    vh.AddTriangle(a + k, b + k, b + k + 1);
                    vh.AddTriangle(a + k, b + k + 1, a + k + 1);
                }
            }
        }

        private static Vector2 Point(Vector2 p, Vector2 corner, float height) => corner - p * height;
    }
}
