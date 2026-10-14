using System.IO;
using Fogbound.Core;
using Fogbound.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Renders screen prefabs off-screen at exact device sizes (no Game view needed) for milestone evidence.
    /// Uses the same CanvasScaler maths as Boot (1080×1920, match 0.5) and applies a simulated safe area.
    /// </summary>
    public static class ScreenCaptureTool
    {
        public readonly struct Device
        {
            public readonly string Name;
            public readonly int Width, Height;     // points (what the layout sees)
            public readonly int Scale;             // pixels per point in the PNG
            public readonly RectOffset SafeInset;  // points: left, right, top, bottom

            public Device(string name, int width, int height, int scale, RectOffset inset)
            {
                Name = name; Width = width; Height = height; Scale = scale; SafeInset = inset;
            }
        }

        public static readonly Device Portrait390 = new Device("portrait_390x844", 390, 844, 2, new RectOffset(0, 0, 47, 34));
        public static readonly Device Landscape1920 = new Device("landscape_1920x1080", 1920, 1080, 1, new RectOffset(0, 0, 0, 0));
        public static readonly Device Portrait360 = new Device("portrait_360x640", 360, 640, 2, new RectOffset(0, 0, 24, 0));

        [MenuItem("Fogbound/Capture/M0 Screens", priority = 70)]
        public static void CaptureM0()
        {
            var dir = Path.Combine(EditorPaths.Reports, "M0");
            foreach (var path in new[] { M0ScreenBuilder.TitlePath, M0ScreenBuilder.SettingsPath })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var d in new[] { Portrait390, Landscape1920, Portrait360 })
                    Capture(prefab, d, Path.Combine(dir, $"{prefab.name}_{d.Name}.jpg"), new SettingsData());
            }
            Debug.Log("[capture] wrote M0 screenshots to " + dir);
        }

        public static void Capture(GameObject prefab, Device device, string outPath, SettingsData settings)
        {
            var pxW = device.Width * device.Scale;
            var pxH = device.Height * device.Scale;
            var rt = new RenderTexture(pxW, pxH, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("CaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
            var canvasGo = new GameObject("CaptureCanvas", typeof(RectTransform), typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave, layer = 5 };
            try
            {
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = ProjectAssets.Theme.fog;
                cam.cullingMask = 1 << 5;
                cam.targetTexture = rt;
                cam.transform.position = new Vector3(0, 0, -100);

                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10;
                // CanvasScaler(1080×1920, match 0.5) in pixels: s = 2^lerp(log2(w/1080), log2(h/1920), 0.5).
                canvas.scaleFactor = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(pxW / 1080f, 2), Mathf.Log(pxH / 1920f, 2), 0.5f));

                var screen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasGo.transform);
                screen.hideFlags = HideFlags.HideAndDontSave;
                ThemeApplier.Apply(screen, ProjectAssets.Theme, settings);
                Canvas.ForceUpdateCanvases();

                var watcher = screen.GetComponent<OrientationWatcher>();
                if (watcher != null) watcher.Refresh(new Vector2(pxW, pxH));
                var inset = device.SafeInset;
                var safe = new Rect(inset.left * device.Scale, inset.bottom * device.Scale,
                    pxW - (inset.left + inset.right) * device.Scale, pxH - (inset.top + inset.bottom) * device.Scale);
                foreach (var area in screen.GetComponentsInChildren<SafeArea>(true)) area.Apply(safe, new Vector2Int(pxW, pxH));

                for (var i = 0; i < 3; i++)
                {
                    Canvas.ForceUpdateCanvases();
                    foreach (var r in screen.GetComponentsInChildren<RectTransform>(true)) LayoutRebuilder.MarkLayoutForRebuild(r);
                    LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)screen.transform);
                }

                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(pxW, pxH, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, pxW, pxH), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                // JPEG keeps milestone evidence small in git; PNG when the caller asks for it.
                File.WriteAllBytes(outPath, outPath.EndsWith(".png") ? tex.EncodeToPNG() : tex.EncodeToJPG(90));
                Object.DestroyImmediate(tex);
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
                Object.DestroyImmediate(camGo);
                rt.Release();
                Object.DestroyImmediate(rt);
            }
        }
    }
}
