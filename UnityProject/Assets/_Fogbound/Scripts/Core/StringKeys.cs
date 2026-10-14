#nullable enable
namespace Fogbound.Core
{
    /// <summary>
    /// Localization keys for case content. Must match tools/extract_strings.py exactly;
    /// the table name for a case is its id (e.g. "c01_clockmaker").
    /// </summary>
    public static class StringKeys
    {
        public static string CaseTitle(string caseId) => $"case.{caseId}.title";
        public static string CaseHeadline(string caseId) => $"case.{caseId}.headline";
        public static string CaseSummary(string caseId) => $"case.{caseId}.summary";
        public static string CaseBriefing(string caseId, int index) => $"case.{caseId}.briefing.{index}";
        public static string HattieOpener(string caseId) => $"case.{caseId}.hattieOpener";
        public static string SceneTitle(string sceneId) => $"scene.{sceneId}.title";
        public static string HotspotText(string sceneId, string hotspotId) => $"hotspot.{sceneId}.{hotspotId}.text";
        public static string SuspectName(string suspectId) => $"suspect.{suspectId}.name";
        public static string SuspectRole(string suspectId) => $"suspect.{suspectId}.role";
        public static string SuspectFallback(string suspectId, int index) => $"suspect.{suspectId}.fallback.{index}";
        public static string SuspectBreak(string suspectId, string variant) => $"suspect.{suspectId}.break.{variant}";
        public static string FactText(FactData f, string variant) => $"fact.{f.Id}.text" + (f.HasVariantText ? "." + variant : "");
        public static string FactCard(FactData f, string variant) => $"fact.{f.Id}.card" + (f.HasVariantCard ? "." + variant : "");
        public static string TopicLabel(string topicId) => $"topic.{topicId}.label";

        /// <summary>Answer key; <paramref name="answerKey"/> is the key present in the JSON (a variant id or "all").</summary>
        public static string TopicAnswer(string topicId, string answerKey) => $"topic.{topicId}.answer.{answerKey}";
        public static string TopicRepeat(string topicId, string answerKey) => $"topic.{topicId}.repeat.{answerKey}";
        public static string TriggerReaction(string triggerId) => $"trigger.{triggerId}.reaction";
        public static string DeductionResult(string deductionId) => $"deduction.{deductionId}.result";
        public static string Motive(string motiveId) => $"motive.{motiveId}";
        public static string Method(string methodId) => $"method.{methodId}";
        public static string Confession(string variant) => $"variant.{variant}.confession";
        public static string RevealStep(string variant, int index) => $"reveal.{variant}.{index}";
        public static string TutorialText(string beatId) => $"tutorial.{beatId}.text";
        public static string TutorialPlaceholder(string beatId) => $"tutorial.{beatId}.placeholder";
    }
}
