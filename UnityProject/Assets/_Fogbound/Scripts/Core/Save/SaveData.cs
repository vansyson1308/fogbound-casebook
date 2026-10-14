#nullable enable
using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Fogbound.Core
{
    // Save schema `fogbound_save_v1` (GDD §17.3) + per-case `attempts` and per-suspect `pressure` (Design Bible §5.9).

    public sealed record SaveData
    {
        public const string StorageKey = "fogbound_save_v1";

        public int V { get; init; } = SaveMigrations.CurrentVersion;
        public IReadOnlyDictionary<string, CaseProgress> Cases { get; init; } = new Dictionary<string, CaseProgress>();
        public DailyProgress Daily { get; init; } = new DailyProgress();
        public int Xp { get; init; }
        public int Shillings { get; init; }
        public int HintsOwned { get; init; }
        public IReadOnlyDictionary<string, string> Decor { get; init; } = new Dictionary<string, string>();
        public IReadOnlyList<string> Outfits { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> InkwellsFound { get; init; } = Array.Empty<string>();
        public SettingsData Settings { get; init; } = new SettingsData();

        public static SaveData New() => new SaveData();
    }

    public sealed record CaseProgress
    {
        public string Variant { get; init; } = "";
        public IReadOnlyList<string> Cards { get; init; } = Array.Empty<string>();
        public int Questions { get; init; }
        public IReadOnlyDictionary<string, int> Patience { get; init; } = new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> Pressure { get; init; } = new Dictionary<string, int>();
        public int Attempts { get; init; }
        public bool TeaUsed { get; init; }
        public int Hints { get; init; }
        public bool Solved { get; init; }
        public int Score { get; init; }
        public string? Rank { get; init; }
        public IReadOnlyList<string> VariantsSolved { get; init; } = Array.Empty<string>();

        // M1 additions (optional in JSON; absent in older saves → defaults, no migration needed).
        public string Status { get; init; } = "inProgress";
        public IReadOnlyList<string> NewCards { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Starred { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Visited { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Broken { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Locked { get; init; } = Array.Empty<string>();
        public IReadOnlyDictionary<string, string> Moods { get; init; } = new Dictionary<string, string>();
        public IReadOnlyDictionary<string, int> TopicAsks { get; init; } = new Dictionary<string, int>();
        public IReadOnlyList<string> UnlockedTopics { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> FiredTriggers { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> Confronted { get; init; } = Array.Empty<string>();
        public int FailedLinks { get; init; }
        public IReadOnlyList<string> Rescues { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> RescuedFacts { get; init; } = Array.Empty<string>();
        public IReadOnlyList<TranscriptEntry> Transcript { get; init; } = Array.Empty<TranscriptEntry>();
        public IReadOnlyList<string> TutorialShown { get; init; } = Array.Empty<string>();
    }

    public sealed record DailyProgress
    {
        public string? LastDate { get; init; }
        public int Streak { get; init; }
        public IReadOnlyDictionary<string, DailyResult> History { get; init; } = new Dictionary<string, DailyResult>();
    }

    public sealed record DailyResult
    {
        public int Score { get; init; }
        public int Q { get; init; }
    }

    public static class TextSizes
    {
        public const string Small = "S";
        public const string Medium = "M";
        public const string Large = "L";
    }

    public sealed record SettingsData
    {
        public string TextSize { get; init; } = TextSizes.Medium;
        public bool ReduceMotion { get; init; }
        public string Lang { get; init; } = "en";
        public bool Hunches { get; init; } = true;
        public bool AccessibleFont { get; init; }
        /// <summary>The player accepted that typed/spoken questions go to our server and a third-party model.</summary>
        public bool AiConsent { get; init; }
    }

    public sealed class SaveFormatException : Exception
    {
        public SaveFormatException(string message, Exception? inner = null) : base(message, inner) { }
    }

    /// <summary>JSON encoding for <see cref="SaveData"/>: camelCase properties, dictionary keys (ids, dates) untouched.</summary>
    public static class SaveCodec
    {
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false } },
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None,
            Converters = { new Newtonsoft.Json.Converters.StringEnumConverter(new CamelCaseNamingStrategy()) },
        };

        public static string ToJson(SaveData data) => JsonConvert.SerializeObject(data, Settings);

        /// <summary>Upgrades older saves to the current version, then parses. Throws <see cref="SaveFormatException"/> if unreadable.</summary>
        public static SaveData FromJson(string json)
        {
            var upgraded = SaveMigrations.Upgrade(json);
            try
            {
                return JsonConvert.DeserializeObject<SaveData>(upgraded, Settings) ?? throw new SaveFormatException("Save JSON is null.");
            }
            catch (JsonException e)
            {
                throw new SaveFormatException($"Save JSON is malformed: {e.Message}", e);
            }
        }
    }
}
