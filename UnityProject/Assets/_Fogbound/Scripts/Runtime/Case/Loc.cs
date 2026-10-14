using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Synchronous access to preloaded string tables for code-driven text (cards, chat, chips). Lookup order:
    /// current locale → English → the caller's fallback (content EN text) → the key. Static labels use LocalizedText.
    /// </summary>
    public sealed class Loc
    {
        public const string UiTable = "ui";
        private const string English = "en";

        private readonly Dictionary<string, StringTable> _current = new Dictionary<string, StringTable>();
        private readonly Dictionary<string, StringTable> _english = new Dictionary<string, StringTable>();
        private readonly HashSet<string> _tables = new HashSet<string> { UiTable };

        public event Action Changed;

        public string Lang => LocalizationSettings.SelectedLocale != null ? LocalizationSettings.SelectedLocale.Identifier.Code : English;

        /// <summary>Loads the tables for the current locale (and English as fallback).</summary>
        public async Task Preload(params string[] tables)
        {
            foreach (var t in tables) _tables.Add(t);
            await LocalizationSettings.InitializationOperation.Task;
            var en = LocalizationSettings.AvailableLocales.GetLocale(new LocaleIdentifier(English));
            foreach (var t in _tables)
            {
                _current[t] = await LocalizationSettings.StringDatabase.GetTableAsync(t).Task;
                if (en != null) _english[t] = await LocalizationSettings.StringDatabase.GetTableAsync(t, en).Task;
            }
            Changed?.Invoke();
        }

        public string Get(string table, string key, string fallback = null)
        {
            if (string.IsNullOrEmpty(key)) return fallback ?? "";
            if (Lookup(_current, table, key, out var value)) return value;
            if (Lookup(_english, table, key, out value)) return value;
            return fallback ?? key;
        }

        public string Ui(string key) => Get(UiTable, key, key);

        public string UiFormat(string key, params object[] args) => string.Format(CultureInfo.CurrentCulture, Ui(key), args);

        private static bool Lookup(Dictionary<string, StringTable> tables, string table, string key, out string value)
        {
            value = null;
            if (!tables.TryGetValue(table, out var t) || t == null) return false;
            var entry = t.GetEntry(key);
            if (entry == null || string.IsNullOrEmpty(entry.LocalizedValue)) return false;
            value = entry.LocalizedValue;
            return true;
        }
    }
}
