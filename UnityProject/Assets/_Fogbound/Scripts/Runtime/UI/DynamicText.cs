using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Marks a label whose text a presenter sets at runtime from localized sources (case tables, Loc). The
    /// "no UI literals" test accepts it in place of LocalizedText; the builder's preview text is never shown in play.
    /// </summary>
    [RequireComponent(typeof(TMPro.TMP_Text))]
    public sealed class DynamicText : MonoBehaviour
    {
        [Tooltip("What fills this label (documentation for the builder/tests).")]
        public string source = "";
    }
}
