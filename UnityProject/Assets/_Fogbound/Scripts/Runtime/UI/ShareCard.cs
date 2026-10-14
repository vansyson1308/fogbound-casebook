using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Renders the 1080×1350 share image (GDD §13.1): case art background, CASE CLOSED stamp, rank badge, numbers.
    /// Never a culprit name or portrait. A root-level prefab (a nested canvas can't change render mode): instantiated
    /// for one Screen Space – Camera render into a texture, then destroyed.
    /// </summary>
    public sealed class ShareCard : MonoBehaviour
    {
        public const int Width = 1080;
        public const int Height = 1350;

        [SerializeField] private Canvas canvas;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text stamp;
        [SerializeField] private TMP_Text numbers;
        [SerializeField] private Image badge;

        /// <returns>PNG bytes, or null if rendering failed.</returns>
        public static async Awaitable<byte[]> Render(ShareCard prefab, GameContext ctx, string titleText, string stampText, string numbersText, string rankId)
        {
            if (prefab == null) return null;
            var card = Instantiate(prefab);
            try
            {
                return await card.RenderSelf(ctx, titleText, stampText, numbersText, rankId);
            }
            finally
            {
                if (card != null) Destroy(card.gameObject);
            }
        }

        private async Awaitable<byte[]> RenderSelf(GameContext ctx, string titleText, string stampText, string numbersText, string rankId)
        {
            title.text = titleText;
            stamp.text = stampText;
            numbers.text = numbersText;
            badge.sprite = ctx.Art.Get("ui_badge_" + CaseSelectScreen.BadgeName(rankId));
            badge.enabled = badge.sprite != null;

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var camGo = new GameObject("ShareCardCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 1 << gameObject.layer;
            cam.targetTexture = rt;
            cam.enabled = false;
            camGo.transform.position = new Vector3(0, 0, -5000);
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 10;
                canvas.gameObject.SetActive(true);
                await Awaitable.NextFrameAsync(destroyCancellationToken);
                Canvas.ForceUpdateCanvases();
                cam.Render();

                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                var png = tex.EncodeToPNG();
                Destroy(tex);
                return png;
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[share] image render failed: {e.Message}");
                return null;
            }
            finally
            {
                Destroy(camGo);
                rt.Release();
                Destroy(rt);
            }
        }
    }
}
