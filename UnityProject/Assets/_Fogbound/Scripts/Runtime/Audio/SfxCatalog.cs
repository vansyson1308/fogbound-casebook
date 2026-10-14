using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// The one-shot effects (GDD §16). Clips in Assets/_Fogbound/Audio/Sfx are generated placeholders
    /// (tools/make_placeholders.py) until the owner supplies final audio; replacing a file keeps every reference.
    /// </summary>
    [CreateAssetMenu(menuName = "Fogbound/Sfx Catalog", fileName = "SfxCatalog")]
    public sealed class SfxCatalog : ScriptableObject
    {
        public AudioClip paper;
        public AudioClip card;
        public AudioClip stamp;
        public AudioClip teacup;
        public AudioClip gasp;

        public AudioClip Clip(SfxId id) => id switch
        {
            SfxId.Paper => paper,
            SfxId.Card => card,
            SfxId.Stamp => stamp,
            SfxId.Teacup => teacup,
            SfxId.Gasp => gasp,
            _ => null,
        };
    }
}
