using System.IO;
using UnityEngine;

namespace Fogbound.EditorTools
{
    public static class EditorPaths
    {
        /// <summary>Repository root (the folder that holds content/, tools/, UnityProject/).</summary>
        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        public static string Content => Path.Combine(RepoRoot, "content");
        public static string Reports => Path.Combine(RepoRoot, "docs", "reports");

        public const string FogboundRoot = "Assets/_Fogbound";
        public const string ArtRoot = FogboundRoot + "/Art";
        public const string ConfigRoot = FogboundRoot + "/Config";
        public const string FontsRoot = FogboundRoot + "/Fonts";
        public const string LocalizationRoot = FogboundRoot + "/Localization";
        public const string ScreensRoot = FogboundRoot + "/Prefabs/Screens";
        public const string BootScene = FogboundRoot + "/Scenes/Boot.unity";
    }
}
