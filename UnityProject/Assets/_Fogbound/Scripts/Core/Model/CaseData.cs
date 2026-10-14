#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace Fogbound.Core
{
    // Immutable records mirroring content/schema/case.schema.json (schema 2).
    // Unknown JSON fields are ignored by CaseLoader; missing optional fields get the defaults below.

    public sealed record CaseData
    {
        public int Schema { get; init; }
        public string Id { get; init; } = "";
        public int Chapter { get; init; }
        public int Order { get; init; }
        public string Title { get; init; } = "";
        public bool Free { get; init; }
        public int Par { get; init; }
        public int Difficulty { get; init; }
        public int MaxAttempts { get; init; } = 3;
        public bool Tutorial { get; init; }
        public bool Daily { get; init; }
        [JsonProperty("public")] public PublicInfo Public { get; init; } = new PublicInfo();
        public IReadOnlyList<string> Reports { get; init; } = Array.Empty<string>();
        public IReadOnlyList<SceneData> Scenes { get; init; } = Array.Empty<SceneData>();
        public IReadOnlyList<SuspectData> Suspects { get; init; } = Array.Empty<SuspectData>();
        public IReadOnlyList<FactData> Facts { get; init; } = Array.Empty<FactData>();
        public IReadOnlyList<TopicData> Topics { get; init; } = Array.Empty<TopicData>();
        public IReadOnlyList<TriggerData> Triggers { get; init; } = Array.Empty<TriggerData>();
        public IReadOnlyList<DeductionData> Deductions { get; init; } = Array.Empty<DeductionData>();
        public AccusationData Accusation { get; init; } = new AccusationData();
        public IReadOnlyList<VariantData> Variants { get; init; } = Array.Empty<VariantData>();
        public IReadOnlyDictionary<string, IReadOnlyList<RevealStep>> Reveal { get; init; } = new Dictionary<string, IReadOnlyList<RevealStep>>();
        public string? HattieOpener { get; init; }
        public IReadOnlyList<TutorialBeat> TutorialBeats { get; init; } = Array.Empty<TutorialBeat>();

        public FactData? Fact(string id) => Facts.FirstOrDefault(f => f.Id == id);
        public SuspectData? Suspect(string id) => Suspects.FirstOrDefault(s => s.Id == id);
        public TopicData? Topic(string id) => Topics.FirstOrDefault(t => t.Id == id);
        public DeductionData? Deduction(string id) => Deductions.FirstOrDefault(d => d.Id == id);
        public VariantData? Variant(string id) => Variants.FirstOrDefault(v => v.Id == id);
    }

    public sealed record PublicInfo
    {
        public string Headline { get; init; } = "";
        public string Summary { get; init; } = "";
        public string? VictimPortrait { get; init; }
        public IReadOnlyList<string> Briefing { get; init; } = Array.Empty<string>();
    }

    public sealed record SceneData
    {
        public string Id { get; init; } = "";
        public string? Title { get; init; }
        public string Art { get; init; } = "";
        public string? Ambience { get; init; }
        public IReadOnlyList<HotspotData> Hotspots { get; init; } = Array.Empty<HotspotData>();
    }

    public static class HotspotKinds
    {
        public const string Evidence = "evidence";
        public const string Flavour = "flavour";
        public const string Inkwell = "inkwell";
        public const string Arc = "arc";
    }

    public sealed record HotspotData
    {
        public string Id { get; init; } = "";
        public string Kind { get; init; } = HotspotKinds.Evidence;
        public string? Fact { get; init; }
        public string? Text { get; init; }
        public string? Overlay { get; init; }
        public IReadOnlyDictionary<string, string>? OverlayByVariant { get; init; }
        public ShapeData Shape { get; init; } = new ShapeData();
        public bool Placeholder { get; init; }
    }

    /// <summary>Normalised rectangle (0..1) over the scene art, origin top-left.</summary>
    public sealed record ShapeData
    {
        public double X { get; init; }
        public double Y { get; init; }
        public double W { get; init; }
        public double H { get; init; }
    }

    public sealed record SuspectData
    {
        public string Id { get; init; } = "";
        public string Name { get; init; } = "";
        public int Age { get; init; }
        public string Role { get; init; } = "";
        public string Portrait { get; init; } = "";
        public string Personality { get; init; } = "";
        public string SpeechStyle { get; init; } = "";

        /// <summary>Raw author text per variant, including TRUE:/LIE: prefixes and "(In truth …)" notes. Never sent to the model.</summary>
        [JsonProperty("coverStory")]
        public IReadOnlyDictionary<string, string> CoverStoryAuthor { get; init; } = new Dictionary<string, string>();

        /// <summary>Cover story with author marks stripped — the only form the AI actor may see. Filled by CaseLoader.</summary>
        [JsonIgnore]
        public IReadOnlyDictionary<string, string> CoverStoryForModel { get; init; } = new Dictionary<string, string>();

        public IReadOnlyDictionary<string, string>? Tells { get; init; }
        public IReadOnlyList<string> DeflectTopics { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> FallbackLines { get; init; } = Array.Empty<string>();
        public IReadOnlyDictionary<string, string>? BreakLine { get; init; }
    }

    public static class FactTypes
    {
        public const string Evidence = "evidence";
        public const string Testimony = "testimony";
        public const string Report = "report";
    }

    public sealed record FactData
    {
        public string Id { get; init; } = "";
        public string Type { get; init; } = FactTypes.Evidence;
        public string Source { get; init; } = "";
        public VariantSet Variants { get; init; } = VariantSet.All;
        public VariantSet Required { get; init; } = VariantSet.None;
        public bool Herring { get; init; }
        public bool Arc { get; init; }
        public string? Icon { get; init; }
        public IReadOnlyDictionary<string, string>? IconByVariant { get; init; }
        public string? Text { get; init; }
        public IReadOnlyDictionary<string, string>? VariantText { get; init; }
        public string? CardText { get; init; }
        public IReadOnlyDictionary<string, string>? VariantCardText { get; init; }
        public IReadOnlyList<string> ClueTokens { get; init; } = Array.Empty<string>();
        public IReadOnlyDictionary<string, IReadOnlyList<string>>? ClueTokensByVariant { get; init; }

        public bool HasVariantText => VariantText != null;
        public bool HasVariantCard => VariantCardText != null;

        public string TextFor(string variant) => VariantText != null ? PerVariant.GetExact(VariantText, variant) ?? "" : Text ?? "";
        public string CardFor(string variant) => VariantCardText != null ? PerVariant.GetExact(VariantCardText, variant) ?? "" : CardText ?? "";
        public string? IconFor(string variant) => IconByVariant != null ? PerVariant.Get(IconByVariant, variant) : Icon;

        public IReadOnlyList<string> TokensFor(string variant)
        {
            if (ClueTokensByVariant == null) return ClueTokens;
            return ClueTokensByVariant.TryGetValue(variant, out var t) ? t : Array.Empty<string>();
        }
    }

    public sealed record TopicData
    {
        public string Id { get; init; } = "";
        public string Suspect { get; init; } = "";
        public string Label { get; init; } = "";
        public IReadOnlyList<string> Aliases { get; init; } = Array.Empty<string>();
        public IReadOnlyDictionary<string, string> Answer { get; init; } = new Dictionary<string, string>();
        public IReadOnlyDictionary<string, string>? RepeatAnswer { get; init; }
        public PerVariantList Reveals { get; init; } = PerVariantList.Empty;
        public PerVariantList RevealsOnRepeat { get; init; } = PerVariantList.Empty;
        public IReadOnlyList<string> Requires { get; init; } = Array.Empty<string>();
        public IReadOnlyList<string> RequiresAny { get; init; } = Array.Empty<string>();
        public VariantSet Variants { get; init; } = VariantSet.All;
    }

    public static class Moods
    {
        public const string Neutral = "neutral";
        public const string Nervous = "nervous";
        public const string Angry = "angry";
        public const string Broken = "broken";
    }

    public sealed record TriggerData
    {
        public string Id { get; init; } = "";
        public string Suspect { get; init; } = "";
        public string Card { get; init; } = "";
        public VariantSet Variants { get; init; } = VariantSet.All;
        public int Pressure { get; init; } = 1;
        public string Reaction { get; init; } = "";
        public string Mood { get; init; } = Moods.Neutral;
        public PerVariantList Reveals { get; init; } = PerVariantList.Empty;
        public IReadOnlyList<string> UnlocksTopics { get; init; } = Array.Empty<string>();
    }

    public sealed record DeductionData
    {
        public string Id { get; init; } = "";
        public IReadOnlyList<string> Pair { get; init; } = Array.Empty<string>();
        public VariantSet Variants { get; init; } = VariantSet.All;
        public string? Suspect { get; init; }
        public string Result { get; init; } = "";
        public bool Tutorial { get; init; }
    }

    public sealed record AccusationData
    {
        public IReadOnlyList<OptionData> Motives { get; init; } = Array.Empty<OptionData>();
        public IReadOnlyList<OptionData> Methods { get; init; } = Array.Empty<OptionData>();
    }

    public sealed record OptionData
    {
        public string Id { get; init; } = "";
        public string Text { get; init; } = "";
    }

    public sealed record VariantData
    {
        public string Id { get; init; } = "";
        public string Culprit { get; init; } = "";
        public string Motive { get; init; } = "";
        public string Method { get; init; } = "";
        public IReadOnlyList<string> Proof { get; init; } = Array.Empty<string>();
        public double Weight { get; init; } = 1;
        public string Confession { get; init; } = "";
    }

    public sealed record RevealStep
    {
        public string Text { get; init; } = "";
        public IReadOnlyList<string> Cards { get; init; } = Array.Empty<string>();
    }

    public sealed record TutorialBeat
    {
        public string Id { get; init; } = "";
        public string When { get; init; } = "";
        public string? Text { get; init; }
        public string? Point { get; init; }
        public string? Placeholder { get; init; }
        public string? MilestoneOnDeduction { get; init; }
    }
}
