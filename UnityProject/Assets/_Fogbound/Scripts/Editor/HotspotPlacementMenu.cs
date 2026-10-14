using Fogbound.Runtime;
using UnityEditor;
using UnityEngine;

namespace Fogbound.EditorTools
{
    /// <summary>Fogbound/Hotspot Placement: toggles the drag-a-rectangle tool on the open Scene tab (Play mode).</summary>
    public static class HotspotPlacementMenu
    {
        private const string MenuPath = "Fogbound/Hotspot Placement";

        [MenuItem(MenuPath, priority = 10)]
        public static void Toggle()
        {
            var tab = Object.FindFirstObjectByType<SceneTab>();
            if (tab == null)
            {
                Debug.LogWarning("[hotspots] open a case's Scene tab in Play mode first.");
                return;
            }
            var tool = tab.GetComponent<HotspotPlacementTool>();
            if (tool != null) Object.Destroy(tool);
            else tab.gameObject.AddComponent<HotspotPlacementTool>();
        }

        [MenuItem(MenuPath, validate = true)]
        private static bool CanToggle() => Application.isPlaying;
    }
}
