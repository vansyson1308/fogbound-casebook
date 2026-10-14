#nullable enable

namespace Fogbound.Services
{
    /// <summary>
    /// Remote Config keys and their in-build defaults (used when the dashboard is unreachable or a key is unset).
    /// The dashboard steps live in docs/LIVEOPS.md (M5).
    /// </summary>
    public static class RemoteKeys
    {
        /// <summary>Kill switch for free text: off → suggested questions only, no model calls (cost emergency).</summary>
        public const string AiEnabled = "ai_enabled";
        public const bool AiEnabledDefault = true;

        /// <summary>"quick" | "standard": forwarded to the proxy, which owns the pinned model per class.</summary>
        public const string AiModelClass = "ai_model_class";
        public const string AiModelClassDefault = "quick";

        /// <summary>JSON array of {date, miniId, variant} for the daily mini (consumed by DailyScheduler, M3).</summary>
        public const string DailySchedule = "daily_schedule";
        public const string DailyScheduleDefault = "[]";

        /// <summary>Price of one hint in Office currency (consumed by the hint shop, M3/M4).</summary>
        public const string HintPrice = "hint_price";
        public const int HintPriceDefault = 1;

        /// <summary>Live-AI questions per app session (0 = unlimited). Steam builds cap by default (live-AI cost rule).</summary>
        public const string InterrogationCap = "interrogation_cap";
#if STEAM
        public const int InterrogationCapDefault = 200;
#else
        public const int InterrogationCapDefault = 0;
#endif
        /// <summary>Extra live questions per session for every owned pack/DLC.</summary>
        public const string InterrogationCapPerPack = "interrogation_cap_per_pack";
        public const int InterrogationCapPerPackDefault = 50;

        /// <summary>Pack id of the seasonal case currently on sale (e.g. "xmas"); empty = none. Owners keep access.</summary>
        public const string SeasonalSale = "seasonal_sale";
        public const string SeasonalSaleDefault = "";

        /// <summary>QA only: list packs whose cases are still on stand-in art ("artPending"). Off in production.</summary>
        public const string ShowArtPending = "show_art_pending";
        public const bool ShowArtPendingDefault = false;

        /// <summary>Remote root for content pack bundles (Addressables).</summary>
        public const string CdnBase = "cdn_base";

        /// <summary>Cloud STT fallback via /v1/stt when the device has no recogniser.</summary>
        public const string SttCloud = SpeechFactory.CloudFlag;
        public const bool SttCloudDefault = false;
    }
}
