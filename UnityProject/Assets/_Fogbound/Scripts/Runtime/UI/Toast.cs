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

        private int _version;

        public void Show(string message, float seconds = 2.5f)
        {
            text.text = message;
            panel.SetActive(true);
            _ = HideLater(++_version, seconds);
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
