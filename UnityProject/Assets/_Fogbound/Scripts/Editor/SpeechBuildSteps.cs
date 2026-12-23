using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Native setup the speech plugins need, applied to generated projects (never by hand-editing manifests):
    /// Android 11+ package visibility for the system RecognitionService (else isRecognitionAvailable is false);
    /// RECORD_AUDIO is already added by Unity because CloudSpeech uses <see cref="Microphone"/>.
    /// iOS: Speech.framework and the two usage strings App Review requires.
    /// </summary>
    public sealed class SpeechAndroidStep : IPostGenerateGradleAndroidProject
    {
        public const string RecognitionAction = "android.speech.RecognitionService";
        private const string AndroidNs = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!FeatureBuildSteps.Has(BuildScripts.VoiceDefine, UnityEditor.Build.NamedBuildTarget.Android)) return;
            var manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifest))
            {
                Debug.LogError($"[speech] manifest not found at {manifest}; on-device recognition will report unavailable.");
                return;
            }
            var doc = new XmlDocument();
            doc.Load(manifest);
            if (AddRecognitionQuery(doc)) doc.Save(manifest);
        }

        /// <summary>Adds &lt;queries&gt;&lt;intent&gt;&lt;action name=RecognitionService/&gt; once. Returns true when changed.</summary>
        public static bool AddRecognitionQuery(XmlDocument doc)
        {
            var root = doc.DocumentElement;
            if (root == null) return false;
            foreach (XmlElement action in root.GetElementsByTagName("action"))
            {
                if (action.GetAttribute("name", AndroidNs) == RecognitionAction && action.ParentNode?.ParentNode?.Name == "queries") return false;
            }
            var queries = doc.CreateElement("queries");
            var intent = doc.CreateElement("intent");
            var a = doc.CreateElement("action");
            a.SetAttribute("name", AndroidNs, RecognitionAction);
            intent.AppendChild(a);
            queries.AppendChild(intent);
            root.AppendChild(queries);
            return true;
        }
    }

    public sealed class SpeechIosStep : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        // DECISION: English usage strings for now; Vietnamese InfoPlist.strings land with store prep (M4).
        public const string SpeechUsage = "Fogbound turns your spoken questions into text so suspects can answer them.";
        public const string MicUsage = "The microphone is used only while you hold the mic button to ask a question.";

        public int callbackOrder => 10;

        /// <summary>Unity refuses an iOS build that uses Microphone without this Player Setting.</summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            if (!FeatureBuildSteps.Has(BuildScripts.VoiceDefine, UnityEditor.Build.NamedBuildTarget.iOS)) return;
            if (report.summary.platform == UnityEditor.BuildTarget.iOS && string.IsNullOrEmpty(UnityEditor.PlayerSettings.iOS.microphoneUsageDescription))
                UnityEditor.PlayerSettings.iOS.microphoneUsageDescription = MicUsage;
        }

        public void OnPostprocessBuild(BuildReport report)
        {
#if UNITY_IOS
            if (report.summary.platform != UnityEditor.BuildTarget.iOS) return;
            if (!FeatureBuildSteps.Has(BuildScripts.VoiceDefine, UnityEditor.Build.NamedBuildTarget.iOS)) return;
            var root = report.summary.outputPath;
            var plistPath = Path.Combine(root, "Info.plist");
            var plist = new UnityEditor.iOS.Xcode.PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSSpeechRecognitionUsageDescription", SpeechUsage);
            plist.root.SetString("NSMicrophoneUsageDescription", MicUsage);
            plist.WriteToFile(plistPath);

            var projPath = UnityEditor.iOS.Xcode.PBXProject.GetPBXProjectPath(root);
            var proj = new UnityEditor.iOS.Xcode.PBXProject();
            proj.ReadFromFile(projPath);
            proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "Speech.framework", false);
            proj.WriteToFile(projPath);
#endif
        }
    }
}
