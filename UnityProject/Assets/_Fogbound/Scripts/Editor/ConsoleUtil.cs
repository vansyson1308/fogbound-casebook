using System;
using System.Reflection;
using UnityEditor;

namespace Fogbound.EditorTools
{
    /// <summary>Clears the Console (no public API exists) so verification runs start from a known-clean state.</summary>
    public static class ConsoleUtil
    {
        [MenuItem("Fogbound/Console/Clear", priority = 100)]
        public static void Clear()
        {
            var logEntries = Type.GetType("UnityEditor.LogEntries, UnityEditor");
            logEntries?.GetMethod("Clear", BindingFlags.Static | BindingFlags.Public)?.Invoke(null, null);
        }
    }
}
