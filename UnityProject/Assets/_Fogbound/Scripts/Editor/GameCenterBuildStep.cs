using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// iOS: links GameKit.framework for Plugins/iOS/FogboundGameKit.mm and adds the Game Center capability
    /// (entitlement), so achievements report once the owner creates them in App Store Connect.
    /// </summary>
    public sealed class GameCenterIosStep : IPostprocessBuildWithReport
    {
        public int callbackOrder => 101;

        public void OnPostprocessBuild(BuildReport report)
        {
#if UNITY_IOS
            if (report.summary.platform != UnityEditor.BuildTarget.iOS) return;
            if (!FeatureBuildSteps.Has(BuildScripts.GameCenterDefine, NamedBuildTarget.iOS)) return;
            var root = report.summary.outputPath;
            var projPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(root);
            var proj = new UnityEditor.iOS.Xcode.PBXProject();
            proj.ReadFromFile(projPath);
            proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "GameKit.framework", false);
            proj.WriteToFile(projPath);

            var capabilities = new UnityEditor.iOS.Xcode.ProjectCapabilityManager(projPath, "Fogbound.entitlements", null, proj.GetUnityMainTargetGuid());
            capabilities.AddGameCenter();
            capabilities.WriteToFile();
#endif
        }
    }
}
