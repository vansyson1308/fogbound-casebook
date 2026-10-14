using System;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Suspect portrait with a 150 ms crossfade between expressions (instant with Reduce motion).</summary>
    public sealed class PortraitView : MonoBehaviour
    {
        public Image front;
        public Image back;
        public float fadeSeconds = 0.15f;

        private int _version;

        public void Show(Sprite sprite, bool reduceMotion)
        {
            if (sprite == null || front.sprite == sprite) return;
            if (reduceMotion || front.sprite == null || !isActiveAndEnabled)
            {
                front.sprite = sprite;
                front.color = Color.white;
                back.enabled = false;
                return;
            }
            back.sprite = front.sprite;
            back.enabled = true;
            back.color = Color.white;
            front.sprite = sprite;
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
}
