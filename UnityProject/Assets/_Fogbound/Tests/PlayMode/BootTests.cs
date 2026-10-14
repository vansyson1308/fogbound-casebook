using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Fogbound.Core;
using Fogbound.Runtime;
using Fogbound.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fogbound.Tests.PlayMode
{
    public class BootTests
    {
        private const string BootScene = "Boot";
        private const float TimeoutSeconds = 20f;

        [UnityTest]
        public IEnumerator Should_ShowTitleAndLogAppOpen_When_BootSceneLoads()
        {
            yield return SceneManager.LoadSceneAsync(BootScene, LoadSceneMode.Single);
            var boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            Assert.IsNotNull(boot, "Bootstrapper in Boot scene");

            var start = Time.realtimeSinceStartup;
            while (!boot.IsBooted && Time.realtimeSinceStartup - start < TimeoutSeconds) yield return null;
            Assert.IsTrue(boot.IsBooted, "boot finished");

            var router = UnityEngine.Object.FindFirstObjectByType<ScreenRouter>();
            Assert.IsInstanceOf<TitleScreen>(router.Top);

            var analytics = ServiceLocator.Current.Analytics as MockAnalytics;
            Assert.IsNotNull(analytics, "Editor runs on mock analytics");
            var open = analytics.Recent.LastOrDefault(r => r.Name == "app_open");
            Assert.IsNotNull(open, "app_open logged");
            CollectionAssert.IsSubsetOf(new[] { "version", "platform", "lang" }, open.Props.Keys.ToArray());
        }

        [UnityTest]
        public IEnumerator Should_ReadBackEqualSave_When_SceneReloaded()
        {
            var dir = Path.Combine(Application.temporaryCachePath, "playmode_save_" + Guid.NewGuid().ToString("N"));
            try
            {
                var data = SaveData.New() with
                {
                    Xp = 340,
                    Shillings = 120,
                    Settings = new SettingsData { TextSize = TextSizes.Large, Lang = "vi", ReduceMotion = true },
                };
                yield return Wait(new SaveStore(new MockStorage(dir)).Save(data));

                yield return SceneManager.LoadSceneAsync(BootScene, LoadSceneMode.Single);
                yield return null;
                yield return SceneManager.LoadSceneAsync(BootScene, LoadSceneMode.Single);

                var store = new SaveStore(new MockStorage(dir));
                var load = store.Load();
                yield return Wait(load);
                Assert.IsFalse(store.IsFresh);
                Assert.AreEqual(SaveCodec.ToJson(data), SaveCodec.ToJson(load.Result));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        private static IEnumerator Wait(Task task)
        {
            var start = Time.realtimeSinceStartup;
            while (!task.IsCompleted && Time.realtimeSinceStartup - start < TimeoutSeconds) yield return null;
            Assert.IsTrue(task.IsCompleted, "task timed out");
            if (task.IsFaulted) throw task.Exception.GetBaseException();
        }
    }
}
