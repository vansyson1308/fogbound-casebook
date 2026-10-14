using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Metadata;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Localization settings, locales (en, vi → falls back to en) and String Table Collections imported from
    /// Assets/_Fogbound/Localization/Source/&lt;lang&gt;/&lt;table&gt;.json (copied there from content/strings by tools/sync_content.py).
    /// The JSON is the source of truth; re-run after every sync.
    /// </summary>
    public static class LocalizationSetup
    {
        public static readonly string[] Languages = { "en", "vi" };
        public const string SourceDir = EditorPaths.LocalizationRoot + "/Source";
        public const string TablesDir = EditorPaths.LocalizationRoot + "/Tables";
        public const string LocalesDir = EditorPaths.LocalizationRoot + "/Locales";

        [MenuItem("Fogbound/Localization/Setup + Import Tables", priority = 40)]
        public static void SetupAndImport()
        {
            var settings = EnsureSettings();
            var locales = Languages.ToDictionary(l => l, EnsureLocale);
            var vi = locales["vi"];
            if (!vi.Metadata.GetMetadatas<FallbackLocale>().Any())
            {
                vi.Metadata.AddMetadata(new FallbackLocale(locales["en"]));
                EditorUtility.SetDirty(vi);
            }
            ImportTables();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        private static LocalizationSettings EnsureSettings()
        {
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings != null) return settings;
            Directory.CreateDirectory(EditorPaths.LocalizationRoot);
            settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            settings.name = "Localization Settings";
            AssetDatabase.CreateAsset(settings, EditorPaths.LocalizationRoot + "/Localization Settings.asset");
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            return settings;
        }

        private static Locale EnsureLocale(string code)
        {
            var existing = LocalizationEditorSettings.GetLocale(code);
            if (existing != null) return existing;
            Directory.CreateDirectory(LocalesDir);
            var id = new LocaleIdentifier(code);
            var locale = Locale.CreateLocale(id);
            locale.name = id.CultureInfo != null ? id.CultureInfo.EnglishName : code;
            AssetDatabase.CreateAsset(locale, $"{LocalesDir}/{locale.name} ({code}).asset");
            LocalizationEditorSettings.AddLocale(locale);
            return locale;
        }

        public static void ImportTables()
        {
            var names = Languages
                .Where(l => Directory.Exists($"{SourceDir}/{l}"))
                .SelectMany(l => Directory.GetFiles($"{SourceDir}/{l}", "*.json"))
                .Select(Path.GetFileNameWithoutExtension)
                .Distinct()
                .OrderBy(n => n)
                .ToArray();
            foreach (var name in names) ImportTable(name);
            RemoveStaleTables(names);
        }

        /// <summary>Drops table collections whose source JSON is gone (a renamed or deleted case, e.g. c04_sample).</summary>
        private static void RemoveStaleTables(IReadOnlyCollection<string> names)
        {
            var stale = LocalizationEditorSettings.GetStringTableCollections()
                .Where(c => !names.Contains(c.TableCollectionName))
                .Where(c => AssetDatabase.GetAssetPath(c).StartsWith(TablesDir + "/"))
                .ToArray();
            foreach (var collection in stale)
            {
                var folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(collection))!.Replace('\\', '/');
                // Deleting the collection's assets also drops their Addressables entries (Localization's asset hooks).
                AssetDatabase.DeleteAsset(folder);
                Debug.Log($"[l10n] removed stale table folder {folder}");
            }
        }

        private static void ImportTable(string name)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(name);
            if (collection == null)
            {
                Directory.CreateDirectory($"{TablesDir}/{name}");
                collection = LocalizationEditorSettings.CreateStringTableCollection(name, $"{TablesDir}/{name}");
            }
            var count = 0;
            foreach (var lang in Languages)
            {
                var src = $"{SourceDir}/{lang}/{name}.json";
                if (!File.Exists(src)) continue;
                var table = (StringTable)collection.GetTable(new LocaleIdentifier(lang))
                            ?? (StringTable)collection.AddNewTable(new LocaleIdentifier(lang));
                var entries = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(src));
                foreach (var kv in entries)
                {
                    table.AddEntry(kv.Key, kv.Value);
                    count++;
                }
                EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(collection.SharedData);
            EditorUtility.SetDirty(collection);
            Debug.Log($"[l10n] table '{name}': {count} entries imported");
        }
    }
}
