using System.IO;
using System.Text.RegularExpressions;
using Fogbound.Runtime;
using UnityEditor;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Fogbound → Land Art: runs tools/land_art.py on ../assets, imports what landed, rebuilds the art catalog and leads
    /// to the first hotspot to re-place. The Python tool does the work and the checks; see its header for the manifest.
    /// </summary>
    public static class LandArtMenu
    {
        private static readonly string Script = Path.Combine("tools", "land_art.py");

        /// <summary>"scene/hotspot" still to open; survives the domain reload into Play mode.</summary>
        private const string PendingKey = "Fogbound.LandArt.FirstHotspot";

        /// <summary>"HOTSPOT caseId sceneId hotspotId", one line per hotspot whose scene art is new.</summary>
        private static readonly Regex HotspotLine = new Regex(@"^\s*HOTSPOT (\S+) (\S+) (\S+)\s*$", RegexOptions.Multiline);

        [MenuItem("Fogbound/Land Art/Dry Run", priority = 3)]
        public static void DryRun() => Run("--dry-run");

        [MenuItem("Fogbound/Land Art/Land", priority = 4)]
        public static void Land()
        {
            if (Run("") is { } output) Imported(output);
        }

        [MenuItem("Fogbound/Land Art/Confirm Hotspots…", priority = 5)]
        public static void ConfirmHotspots()
        {
            if (EditorUtility.DisplayDialog("Confirm hotspots",
                    "Every hotspot of every landed scene sits on its painted object?\n\nWhen the art is complete, this puts the pack on sale in the next build.",
                    "All re-placed", "Not yet")
                && Run("--hotspots-confirmed") is { } output) Imported(output);
        }

        [MenuItem("Fogbound/Land Art/Undo Last Landing", priority = 6)]
        public static void Undo()
        {
            if (Run("--undo") is { } output) Imported(output);
        }

        /// <summary>Returns the tool's output, or null if it refused.</summary>
        private static string Run(string args)
        {
            var (code, output) = ContentMenu.RunPython(Script, args);
            if (code != 0)
            {
                Debug.LogError($"[land art] exit {code}\n{output}");
                return null;
            }
            Debug.Log("[land art] " + output);
            return output;
        }

        private static void Imported(string output)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[land art] Leave Play mode, then run Fogbound → Land Art → Land once more to import and catalog the new files.");
                return;
            }
            AssetDatabase.Refresh();
            M1ScreenBuilder.BuildArtCatalog();
            var first = HotspotLine.Match(output);
            if (!first.Success) return;
            // The placement tool draws over the running scene screen, so it opens as soon as that scene is on screen.
            SessionState.SetString(PendingKey, $"{first.Groups[2].Value}/{first.Groups[3].Value}");
            Debug.LogWarning($"[land art] {HotspotLine.Matches(output).Count} hotspots to re-place, first {first.Groups[3].Value} in {first.Groups[1].Value}, scene {first.Groups[2].Value}. " +
                             "Enter Play mode and open that scene: the hotspot tool opens on it. Afterwards: Fogbound → Land Art → Confirm Hotspots.");
        }

        [InitializeOnLoadMethod]
        private static void Watch() => EditorApplication.update += OpenToolWhenSceneShows;

        private static void OpenToolWhenSceneShows()
        {
            if (!EditorApplication.isPlaying) return;
            var pending = SessionState.GetString(PendingKey, "");
            if (pending.Length == 0) return;
            var tab = Object.FindFirstObjectByType<SceneTab>();
            var at = pending.Split('/');
            if (tab == null || !tab.isActiveAndEnabled || tab.CurrentSceneId != at[0]) return;
            SessionState.EraseString(PendingKey);
            if (tab.GetComponent<HotspotPlacementTool>() == null) HotspotPlacementMenu.Toggle();
            tab.Highlight(at[0], at[1]);
        }
    }
}
