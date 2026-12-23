#nullable enable
using System;

namespace Fogbound.Core
{
    /// <summary>
    /// The Settings screen as data: each control is a (group, value) choice. Pure, so presenters stay logic-free.
    /// </summary>
    public static class SettingsRules
    {
        public const string TextSize = "textSize";
        public const string ReduceMotion = "reduceMotion";
        public const string Hunches = "hunches";
        public const string AccessibleFont = "accessibleFont";
        public const string Lang = "lang";
        public const string AiReplies = "aiReplies";
        public const string Analytics = "analytics";

        public const string On = "on";
        public const string Off = "off";

        public static readonly string[] Languages = { "en", "vi" };

        public static SettingsData Apply(SettingsData s, string group, string value)
        {
            switch (group)
            {
                case TextSize:
                    if (value != TextSizes.Small && value != TextSizes.Medium && value != TextSizes.Large)
                        throw new ArgumentException($"Unknown text size '{value}'.", nameof(value));
                    return s with { TextSize = value };
                case ReduceMotion: return s with { ReduceMotion = ParseOnOff(value) };
                case Hunches: return s with { Hunches = ParseOnOff(value) };
                case AccessibleFont: return s with { AccessibleFont = ParseOnOff(value) };
                case AiReplies: return s with { AiConsent = ParseOnOff(value) };
                case Analytics: return s with { Analytics = ParseOnOff(value), AnalyticsAsked = true };
                case Lang:
                    if (Array.IndexOf(Languages, value) < 0) throw new ArgumentException($"Unsupported language '{value}'.", nameof(value));
                    return s with { Lang = value };
                default:
                    throw new ArgumentException($"Unknown settings group '{group}'.", nameof(group));
            }
        }

        public static string Selected(SettingsData s, string group) => group switch
        {
            TextSize => s.TextSize,
            ReduceMotion => OnOff(s.ReduceMotion),
            Hunches => OnOff(s.Hunches),
            AccessibleFont => OnOff(s.AccessibleFont),
            AiReplies => OnOff(s.AiConsent),
            Analytics => OnOff(s.AnalyticsAllowed),
            Lang => s.Lang,
            _ => throw new ArgumentException($"Unknown settings group '{group}'.", nameof(group)),
        };

        /// <summary>Text scale for a size token; unknown tokens read as medium.</summary>
        public static float Scale(string textSize) => textSize switch
        {
            TextSizes.Small => 0.875f,
            TextSizes.Large => 1.2f,
            _ => 1f,
        };

        private static string OnOff(bool b) => b ? On : Off;

        private static bool ParseOnOff(string value) => value switch
        {
            On => true,
            Off => false,
            _ => throw new ArgumentException($"Expected on/off, got '{value}'.", nameof(value)),
        };
    }
}
