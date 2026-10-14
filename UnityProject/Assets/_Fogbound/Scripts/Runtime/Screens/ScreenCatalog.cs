using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>Every screen prefab in one asset, so screens can open each other without circular prefab references.</summary>
    [CreateAssetMenu(menuName = "Fogbound/Screen Catalog", fileName = "ScreenCatalog")]
    public sealed class ScreenCatalog : ScriptableObject
    {
        public TitleScreen title;
        public SettingsScreen settings;
        public CaseSelectScreen caseSelect;
        public BriefingScreen briefing;
        public CaseScreen caseScreen;
        public SuspectScreen suspect;
        public AccusationScreen accusation;
        public VerdictScreen verdict;
        public MorningEditionScreen morningEdition;
        public StudyScreen study;
        public ShopScreen shop;
        /// <summary>Root-level share image template (not a screen).</summary>
        public ShareCard shareCard;
    }
}
