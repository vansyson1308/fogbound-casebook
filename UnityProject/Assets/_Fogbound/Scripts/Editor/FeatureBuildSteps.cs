using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Leaves the native plug-ins of switched-off features out of the player: a binary that carries microphone, speech or
    /// Game Center code is asked about it in review. Which features a build has: docs/release/BUILD_KIT.md.
    /// </summary>
    public sealed class FeatureBuildSteps : IPreprocessBuildWithReport
    {
        private static readonly (string path, string define)[] Plugins =
        {
            ("Assets/Plugins/iOS/FogboundSpeech.mm", BuildScripts.VoiceDefine),
            ("Assets/Plugins/Android/FogboundSpeech.java", BuildScripts.VoiceDefine),
            ("Assets/Plugins/iOS/FogboundGameKit.mm", BuildScripts.GameCenterDefine),
        };

        // Before every other step of ours.
        public int callbackOrder => 0;

        /// <summary>The feature is asked for by this build (FOGBOUND_FEATURES) or committed in Player Settings.</summary>
        public static bool Has(string define, NamedBuildTarget target) =>
            BuildScripts.RequestedFeatures().Contains(define) || PlayerSettings.GetScriptingDefineSymbols(target).Split(';').Contains(define);

        public void OnPreprocessBuild(BuildReport report)
        {
            var target = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(report.summary.platform));
            foreach (var (path, define) in Plugins)
            {
                if (!(AssetImporter.GetAtPath(path) is PluginImporter plugin)) throw new BuildFailedException($"{path} is missing or is not a plug-in");
                var include = Has(define, target);
                // Not serialised: the importer's committed settings stay as they are.
                plugin.SetIncludeInBuildDelegate(_ => include);
            }
        }
    }
}
