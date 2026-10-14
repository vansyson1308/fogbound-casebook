using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Drifts the <c>Fogbound/UI/FogDrift</c> material on this Graphic. Uses its own material instance and unscaled
    /// time; with "Reduce motion" on, the fog holds still.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class FogDrift : MonoBehaviour
    {
        private static readonly int DriftId = Shader.PropertyToID("_Drift");
        private static readonly int DensityId = Shader.PropertyToID("_Density");
        private static readonly int ScaleId = Shader.PropertyToID("_Scale");

        public Vector2 speed = new Vector2(0.035f, 0.008f);
        [Range(0, 1)] public float density = 0.45f;
        public float scale = 3f;

        private Material _material;
        private Vector2 _offset;

        private void Awake()
        {
            var graphic = GetComponent<Graphic>();
            if (graphic.material == null || graphic.material.shader.name != "Fogbound/UI/FogDrift") return;
            _material = new Material(graphic.material) { name = graphic.material.name + " (instance)" };
            _material.SetFloat(DensityId, density);
            _material.SetFloat(ScaleId, scale);
            graphic.material = _material;
        }

        private void Update()
        {
            if (_material == null || Atmosphere.ReduceMotion(this)) return;
            _offset += speed * Time.unscaledDeltaTime;
            _material.SetVector(DriftId, _offset);
        }

        public Vector2 Offset => _offset;

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
