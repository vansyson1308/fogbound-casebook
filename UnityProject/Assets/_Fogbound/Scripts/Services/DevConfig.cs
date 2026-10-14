#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using UnityEngine;

namespace Fogbound.Services
{
    /// <summary>Editor/dev settings: player id override, profile override and the mock Remote Config values.</summary>
    [CreateAssetMenu(menuName = "Fogbound/Dev Config", fileName = "DevConfig")]
    public sealed class DevConfig : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            [Tooltip("Plain value for string/number/bool, JSON for anything else.")]
            public string value;
        }

        [Tooltip("Empty = a random id persisted on this machine.")]
        public string playerIdOverride = "";
        public string playerName = "Detective";
        [Tooltip("Editor only: use this profile instead of Mock.")]
        public bool overrideEditorProfile;
        public ServicesProfile editorProfile = ServicesProfile.Mock;
        public bool logAnalytics = true;

        [Header("Live AI (Editor)")]
        [Tooltip("Use the proxy actor in the Editor instead of the scripted mock.")]
        public bool useLiveAi;
        [Tooltip("e.g. http://localhost:8787 (wrangler dev) or the deployed Worker URL. Not a secret.")]
        public string proxyUrl = "";
        [Tooltip("Dev bearer accepted by /v1/session in ENV=dev only. Never ship it.")]
        public string devToken = "";
        public List<Entry> remoteConfig = new List<Entry>();
    }

    /// <summary>Remote Config backed by <see cref="DevConfig.remoteConfig"/>.</summary>
    public sealed class MockRemoteConfig : IRemoteConfig
    {
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

        public MockRemoteConfig(IEnumerable<DevConfig.Entry> entries)
        {
            foreach (var e in entries)
                if (!string.IsNullOrEmpty(e.key)) _values[e.key] = e.value ?? "";
        }

        public T Get<T>(string key, T fallback)
        {
            if (!_values.TryGetValue(key, out var raw)) return fallback;
            try
            {
                var type = typeof(T);
                if (type == typeof(string)) return (T)(object)raw;
                if (type.IsPrimitive || type == typeof(decimal))
                    return (T)Convert.ChangeType(raw, type, CultureInfo.InvariantCulture);
                var parsed = JsonConvert.DeserializeObject<T>(raw);
                return parsed == null ? fallback : parsed;
            }
            catch (Exception e) when (e is FormatException || e is InvalidCastException || e is OverflowException || e is JsonException)
            {
                Debug.LogWarning($"[config] '{key}' = '{raw}' is not a {typeof(T).Name}; using fallback. ({e.Message})");
                return fallback;
            }
        }
    }
}
