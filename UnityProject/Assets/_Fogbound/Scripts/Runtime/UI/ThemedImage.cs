using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>Tints an Image with a palette token.</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class ThemedImage : MonoBehaviour
    {
        public PaletteToken color = PaletteToken.Parchment;
        [Range(0f, 1f)] public float alpha = 1f;

        public void Apply(FogboundTheme theme)
        {
            var c = theme.Get(color);
            c.a = alpha;
            GetComponent<Graphic>().color = c;
        }
    }
}
