using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Gaslight flicker: modulates this Graphic's alpha with smooth noise plus rare dips. Steady with "Reduce motion".
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class GaslightFlicker : MonoBehaviour
    {
        [Range(0, 1)] public float amplitude = 0.18f;
        public float frequency = 2.2f;

        private Graphic _graphic;
        private float _baseAlpha;
        private float _seed;

        private void Awake()
        {
            _graphic = GetComponent<Graphic>();
            _baseAlpha = _graphic.color.a;
            _seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            var c = _graphic.color;
            c.a = Atmosphere.ReduceMotion(this) ? _baseAlpha : _baseAlpha * Level(Time.unscaledTime);
            _graphic.color = c;
        }

        /// <summary>Brightness multiplier in [1 − amplitude, 1].</summary>
        public float Level(float t)
        {
            var n = Mathf.PerlinNoise(_seed, t * frequency);
            var dip = Mathf.PerlinNoise(_seed + 31.7f, t * frequency * 3.1f) > 0.82f ? 0.5f : 0f;
            return 1f - amplitude * Mathf.Clamp01(n * 0.8f + dip);
        }
    }
}
