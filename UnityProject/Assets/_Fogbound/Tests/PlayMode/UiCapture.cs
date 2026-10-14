using System.Collections;
using System.IO;
using Fogbound.Runtime;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>
    /// Renders the live UI canvas at an exact device size into a JPEG (milestone evidence), then restores it.
    /// Uses the CanvasScaler maths of Boot (1080×1920, match 0.5) and a simulated safe area.
    /// </summary>
    public static class UiCapture
    {
        public static string ReportsDir(string milestone) =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "reports", milestone));

        /// <param name="insets">Safe-area insets in points: left, right, top, bottom.</param>
        public static IEnumerator Capture(Canvas canvas, int widthPt, int heightPt, int scale, Vector4 insets, string path)
        {
            var w = widthPt * scale;
            var h = heightPt * scale;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("UiCaptureCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 1 << 5;
            cam.targetTexture = rt;
            cam.transform.position = new Vector3(0, 0, -100);

            var scaler = canvas.GetComponent<CanvasScaler>();
            var oldMode = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10;
            scaler.enabled = false;
            canvas.scaleFactor = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(w / 1080f, 2), Mathf.Log(h / 1920f, 2), 0.5f));

            void ApplySafe()
            {
                var safe = new Rect(insets.x * scale, insets.w * scale, w - (insets.x + insets.y) * scale, h - (insets.z + insets.w) * scale);
                foreach (var area in canvas.GetComponentsInChildren<SafeArea>(true)) area.Apply(safe, new Vector2Int(w, h));
            }

            ApplySafe();
            yield return null; // let OrientationWatchers, layout groups and SceneTab react to the new size
            ApplySafe();
            yield return null;
            ApplySafe();
            Canvas.ForceUpdateCanvases();
            foreach (var r in canvas.GetComponentsInChildren<RectTransform>()) UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild(r);
            Canvas.ForceUpdateCanvases();
            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToJPG(90));
            Object.Destroy(tex);

            canvas.renderMode = oldMode;
            canvas.worldCamera = null;
            scaler.enabled = true;
            foreach (var area in canvas.GetComponentsInChildren<SafeArea>(true)) area.ApplyFromScreen();
            Object.Destroy(camGo);
            rt.Release();
            Object.Destroy(rt);
            yield return null;
        }
    }
}
