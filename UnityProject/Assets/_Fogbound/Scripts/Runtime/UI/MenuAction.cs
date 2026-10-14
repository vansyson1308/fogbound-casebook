using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Tags a button with an action id so a screen can wire the same action in both layouts.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class MenuAction : MonoBehaviour
    {
        public string action = "";
    }
}
