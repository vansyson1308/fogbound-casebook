using System.Linq;
using Fogbound.EditorTools;
using Fogbound.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Tests.EditMode
{
    /// <summary>M2 polish: atmosphere layers on Title/Scene never take taps; every SFX cue has a clip; flicker bounds.</summary>
    public class PolishTests
    {
        [Test]
        public void Should_DriftFogAndFlickerGaslight_When_TitleBuiltInBothOrientations()
        {
            var title = AssetDatabase.LoadAssetAtPath<GameObject>(M0ScreenBuilder.TitlePath);
            var w = title.GetComponent<OrientationWatcher>();
            foreach (var layout in new[] { w.portrait, w.landscape })
            {
                Assert.IsNotNull(layout.GetComponentInChildren<FogDrift>(true), layout.name + ": fog");
                Assert.IsNotNull(layout.GetComponentInChildren<GaslightFlicker>(true), layout.name + ": gaslight");
            }
            AssertNoRaycasts(title);
        }

        [Test]
        public void Should_KeepHotspotsTappable_When_SceneHasFog()
        {
            var screen = AssetDatabase.LoadAssetAtPath<GameObject>(EditorPaths.ScreensRoot + "/CaseScreen.prefab");
            var tab = screen.GetComponentInChildren<SceneTab>(true);
            var fog = tab.GetComponentInChildren<FogDrift>(true);
            Assert.IsNotNull(fog, "scene fog");
            Assert.AreEqual(AtmosphereBuilder.ShaderName, fog.GetComponent<Image>().material.shader.name);
            AssertNoRaycasts(screen);
        }

        [Test]
        public void Should_HaveClipForEveryCue_When_SfxCatalogBuilt()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SfxCatalog>(AtmosphereBuilder.SfxCatalogPath);
            Assert.IsNotNull(catalog);
            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
                Assert.IsNotNull(catalog.Clip(id), id.ToString());
        }

        [Test]
        public void Should_WireSfxCatalog_When_BootSceneBuilt()
        {
            var scene = EditorSceneManager.OpenScene(EditorPaths.BootScene, OpenSceneMode.Additive);
            try
            {
                var boot = scene.GetRootGameObjects().Select(g => g.GetComponent<Bootstrapper>()).First(b => b != null);
                Assert.IsNotNull(new SerializedObject(boot).FindProperty("sfx").objectReferenceValue);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void Should_StayWithinAmplitude_When_GaslightFlickers()
        {
            var go = new GameObject("flicker", typeof(RectTransform), typeof(Image));
            try
            {
                var f = go.AddComponent<GaslightFlicker>();
                for (var t = 0f; t < 30f; t += 0.07f)
                {
                    var level = f.Level(t);
                    Assert.That(level, Is.InRange(1f - f.amplitude - 1e-4f, 1f + 1e-4f));
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Should_DropRepeatedCue_When_PlayedWithinWindow()
        {
            var sfx = Sfx.Silent;
            sfx.Play(SfxId.Card);
            sfx.Play(SfxId.Card);
            sfx.Play(SfxId.Gasp);
            CollectionAssert.AreEqual(new[] { SfxId.Card, SfxId.Gasp }, sfx.History.ToArray());
        }

        private static void AssertNoRaycasts(GameObject root)
        {
            foreach (var g in root.GetComponentsInChildren<Graphic>(true).Where(g => g.GetComponent<FogDrift>() || g.GetComponent<GaslightFlicker>()))
                Assert.IsFalse(g.raycastTarget, g.name + " must not block taps");
        }
    }
}
