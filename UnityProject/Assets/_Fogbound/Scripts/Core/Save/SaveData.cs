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

        // M3 additions (absent in older saves → defaults).
        /// <summary>Décor items bought (ids); placed items live in <see cref="Decor"/> (slot → item).</summary>
        public IReadOnlyList<string> DecorOwned { get; init; } = Array.Empty<string>();
        /// <summary>Slot of the most recently placed item — Inkwell sits there.</summary>
        public string? LastPlacedSlot { get; init; }
        /// <summary>Free-text questions asked over all cases (achievement counter).</summary>
        public int FreeQuestions { get; init; }
        public IReadOnlyList<string> Achievements { get; init; } = Array.Empty<string>();
        /// <summary>"caseId:variant" keys already paid XP/Shillings (replays and reopens pay nothing).</summary>
        public IReadOnlyList<string> Rewarded { get; init; } = Array.Empty<string>();

        // M4 additions.
        /// <summary>Content packs unlocked by purchase or restore (e.g. "pack1").</summary>
        public IReadOnlyList<string> OwnedPacks { get; init; } = Array.Empty<string>();
        public NotifyPrefs Notify { get; init; } = new NotifyPrefs();

        // Release additions.
        /// <summary>Verified store rights by product id. Holds an opaque id only: never a receipt or a store transaction id.</summary>
        public IReadOnlyDictionary<string, EntitlementRecord> Entitlements { get; init; } = new Dictionary<string, EntitlementRecord>();

        /// <summary>Packs whose one-time invitation has been shown. It is never shown twice; the shop stays open.</summary>
        public IReadOnlyList<string> OffersSeen { get; init; } = Array.Empty<string>();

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

    /// <summary>Local notification opt-in (offered after the first daily solve).</summary>
    public sealed record NotifyPrefs
    {
        public bool Asked { get; init; }
        public bool Enabled { get; init; }
        /// <summary>Local hour for "The Morning Edition is out".</summary>
        public int Hour { get; init; } = 8;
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

        // M3 additions (absent in older saves → defaults).
        public bool Solved { get; init; }
        public int Hints { get; init; }
        public int Seconds { get; init; }
        public string MiniId { get; init; } = "";
        public string Variant { get; init; } = "";
        public int Number { get; init; }
        public int Clues { get; init; }
        public int CluesTotal { get; init; }
        public int Deductions { get; init; }
        public int DeductionsTotal { get; init; }

        /// <summary>Hints mark a result as assisted on the leaderboard.</summary>
        [JsonIgnore] public bool Assisted => Hints > 0;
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
        /// <summary>Share play statistics (gameplay events only). Off until the player says yes.</summary>
        public bool Analytics { get; init; }
        /// <summary>The player has answered the statistics question (either way). Older saves were never asked.</summary>
        public bool AnalyticsAsked { get; init; }

        /// <summary>The only value that may start collection.</summary>
        [JsonIgnore] public bool AnalyticsAllowed => Analytics && AnalyticsAsked;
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
