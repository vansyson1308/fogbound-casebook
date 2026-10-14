using System.IO;
using Fogbound.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// M2 polish built from code: the fog material, fog/gaslight layers for Title and Scene, and the SFX catalog.
    /// </summary>
    public static class AtmosphereBuilder
    {
        public const string ShaderName = "Fogbound/UI/FogDrift";
        public const string FogMaterialPath = "Assets/_Fogbound/Materials/FogDrift.mat";
        public const string GlowPath = EditorPaths.ArtRoot + "/Generated/ui_glow.png";
        public const string SfxRoot = "Assets/_Fogbound/Audio/Sfx";
        public const string SfxCatalogPath = "Assets/_Fogbound/Audio/SfxCatalog.asset";

        private static readonly Color Mist = new Color32(0xC9, 0xD3, 0xD1, 0xFF);
        private static readonly Color Gaslight = new Color32(0xE8, 0xA3, 0x3D, 0xFF);

        public static Material FogMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FogMaterialPath);
            if (mat != null) return mat;
            var shader = Shader.Find(ShaderName);
            if (shader == null) throw new FileNotFoundException($"Shader '{ShaderName}' is not imported.");
            Directory.CreateDirectory(Path.GetDirectoryName(FogMaterialPath));
            mat = new Material(shader) { name = "FogDrift" };
            AssetDatabase.CreateAsset(mat, FogMaterialPath);
            AssetDatabase.SaveAssets();
            return mat;
        }

        /// <summary>Full-bleed drifting fog layer (never blocks taps).</summary>
        public static Image Fog(Transform parent, float density, float scale)
        {
            var img = Layer("Fog", parent);
            img.color = Mist;
            img.material = FogMaterial();
            // Per-layer look goes on the material instance FogDrift makes; the shared asset keeps defaults.
            var drift = img.gameObject.AddComponent<FogDrift>();
            drift.density = density;
            drift.scale = scale;
            return img;
        }

        /// <summary>A warm gaslight pool that flickers; anchored in normalized parent space.</summary>
        public static Image Glow(Transform parent, Vector2 anchorMin, Vector2 anchorMax, float alpha)
        {
            var img = Layer("Gaslight", parent);
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GlowPath);
            img.color = new Color(Gaslight.r, Gaslight.g, Gaslight.b, alpha);
            var rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.gameObject.AddComponent<GaslightFlicker>();
            return img;
        }

        public static SfxCatalog BuildSfxCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SfxCatalog>(SfxCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SfxCatalog>();
                AssetDatabase.CreateAsset(catalog, SfxCatalogPath);
            }
            catalog.paper = Clip("paper");
            catalog.card = Clip("card");
            catalog.stamp = Clip("stamp");
            catalog.teacup = Clip("teacup");
            catalog.gasp = Clip("gasp");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static AudioClip Clip(string name)
        {
            var path = $"{SfxRoot}/sfx_{name}.wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogError($"[sfx] missing {path}; run python tools/make_placeholders.py");
            return clip;
        }

        private static Image Layer(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
            go.transform.SetParent(parent, false);
            var rt = UiFactory.Stretch(go.GetComponent<RectTransform>());
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }
    }
}
