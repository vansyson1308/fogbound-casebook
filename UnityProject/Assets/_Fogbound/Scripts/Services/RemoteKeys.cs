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

        /// <summary>Cloud STT fallback via /v1/stt when the device has no recogniser.</summary>
        public const string SttCloud = SpeechFactory.CloudFlag;
        public const bool SttCloudDefault = false;
    }
}
