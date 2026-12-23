using System;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Fills a TMP label from a Localization string table and follows locale changes. The text baked into the
    /// prefab is only an Editor preview (filled from content/strings/en by the screen builder).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        public string table = "ui";
        public string key = "";

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            _ = RefreshAsync();
        }

        private void OnDisable()
        {
            if (!Application.isPlaying) return;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
        }

        public void SetKey(string newKey)
        {
            key = newKey;
            if (isActiveAndEnabled && Application.isPlaying) _ = RefreshAsync();
        }

        private void OnLocaleChanged(Locale locale) => _ = RefreshAsync();

        private async Awaitable RefreshAsync()
        {
            var wanted = key;
            if (string.IsNullOrEmpty(wanted)) return;
            try
            {
                var value = await LocalizationSettings.StringDatabase.GetLocalizedStringAsync(table, wanted).Task;
                destroyCancellationToken.ThrowIfCancellationRequested();
                // The key may have changed (or been cleared for a runtime text) while the table loaded.
                if (wanted == key && !string.IsNullOrEmpty(value)) GetComponent<TMP_Text>().text = value;
            }
            catch (OperationCanceledException)
            {
                // Label destroyed while the table loaded — nothing to update.
            }
            catch (Exception e)
            {
                Debug.LogError($"[l10n] {table}/{key}: {e.Message}");
            }
        }
    }
}
