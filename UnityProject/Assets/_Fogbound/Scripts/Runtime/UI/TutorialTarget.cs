using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Something a tutorial beat can point at. Ids follow the content's "point" field: a hotspot id ("h_clocks"),
    /// "suspect:&lt;id&gt;", "tab:&lt;name&gt;" or "accuse".
    /// </summary>
    public sealed class TutorialTarget : MonoBehaviour
    {
        public string id = "";
    }
}
