using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fogbound.Core;
using Fogbound.Runtime;
using Fogbound.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>M2 polish at runtime: fog drifts unless Reduce motion is on; opening a screen rustles paper.</summary>
    public class PolishFlowTests
    {
        private const float Timeout = 20f;

        private string _dir;
        private Bootstrapper _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "polish_" + Guid.NewGuid().ToString("N"));
            ServiceLocator.Install(new ServiceSet(new MockStorage(_dir), new MockAiActor(_ => null), new MockSpeech(), new MockPurchases(),
                new MockLeaderboard("T"), new MockShare(), new MockAnalytics(false), new MockNotify(),
                new MockRemoteConfig(new DevConfig.Entry[0]), new MockPlayer("polish-player", "T", "en")));
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            yield return Until(() => _boot.IsBooted);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ServiceLocator.Uninstall();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Should_FreezeFog_When_ReduceMotionOn()
        {
            var fog = _boot.Router.Top.GetComponentsInChildren<FogDrift>(false).First();
            var start = fog.Offset;
            yield return Frames(10);
            Assert.AreNotEqual(start, fog.Offset, "fog drifts by default");
            yield return UiCapture.Capture(Canvas, 390, 844, 2, Vector4.zero, Path.Combine(UiCapture.ReportsDir("M2"), "Title_fog_portrait_390x844.jpg"));

            var update = _boot.Context.UpdateSettings(s => s with { ReduceMotion = true });
            yield return Until(() => update.IsCompleted);
            var held = fog.Offset;
            yield return Frames(10);
            Assert.AreEqual(held, fog.Offset, "Reduce motion holds the fog still");
        }

        [UnityTest]
        public IEnumerator Should_RustlePaper_When_ScreenOpens()
        {
            var router = _boot.Router;
            router.Top.GetComponentsInChildren<MenuAction>(false).First(m => m.action == TitleScreen.Cases).GetComponent<Button>().onClick.Invoke();
            yield return Until(() => router.Top is CaseSelectScreen);
            Assert.AreEqual(SfxId.Paper, _boot.Context.Sfx.History.LastOrDefault());
        }

        private Canvas Canvas => _boot.Router.GetComponentInParent<Canvas>();

        private static IEnumerator Frames(int n)
        {
            for (var i = 0; i < n; i++) yield return null;
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > Timeout) Assert.Fail("timed out");
                yield return null;
            }
        }
    }
}
