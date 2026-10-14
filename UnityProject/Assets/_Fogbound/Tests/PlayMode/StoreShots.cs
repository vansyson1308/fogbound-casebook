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
    /// <summary>
    /// Store screenshots (App Store 6.9" 1290×2796 and 6.7" 1284×2778, Steam/Play landscape 1920×1080) of the real
    /// screens with real content, written to docs/store/assets/screenshots. Explicit: run from Unity menu
    /// Fogbound → Store → Capture Store Screenshots (not part of the normal suite).
    /// </summary>
    [Explicit("Writes store screenshots; run on demand")]
    public class StoreShots
    {
        private static readonly (int w, int h, int scale, Vector4 insets)[] Sizes =
        {
            (430, 932, 3, new Vector4(0, 0, 59, 34)),  // 1290×2796
            (428, 926, 3, new Vector4(0, 0, 47, 34)),  // 1284×2778
            (1920, 1080, 1, Vector4.zero),             // 1920×1080
        };

        private string _dir;
        private Bootstrapper _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "store_" + Guid.NewGuid().ToString("N"));
            ServiceLocator.Install(new ServiceSet(new MockStorage(_dir), new MockAiActor(_ => null), new MockSpeech(), new MockPurchases(),
                new MockLeaderboard("Inspector Ada"), new MockShare(), new MockAnalytics(false), new MockNotify(),
                new MockRemoteConfig(new DevConfig.Entry[0]), new MockPlayer("store", "Ada", "en")));
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            yield return Until(() => _boot.IsBooted);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _boot?.Context?.CloseCase();
            ServiceLocator.Uninstall();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Capture_StoreScreenshots()
        {
            var ctx = _boot.Context;
            var router = _boot.Router;
            yield return Shoot("01_title");

            var opened = false;
            async Awaitable Open()
            {
                await ctx.OpenCase("c01_clockmaker", default);
                opened = true;
            }
            _ = Open();
            yield return Until(() => opened);
            var c = ctx.ActiveCase;
            // Play the first half of the chips-only route so the Casebook, transcript and Board have content.
            var plan = SolutionPlanner.Plan(c.Data, c.State.Variant, c.Session.Variant.Proof).ToArray();
            // Store shots show play in progress, not the tutorial overlay.
            foreach (var beat in c.Data.TutorialBeats) c.MarkTutorialShown(beat.Id);
            foreach (var a in plan.Take(plan.Length * 3 / 4))
            {
                if (a.Produces.Length > 0 && c.State.Knows(a.Produces)) continue;
                switch (a.Kind)
                {
                    case PlanActionKind.Collect: c.Collect(a.Target); break;
                    case PlanActionKind.Ask: c.AskTopic(a.Suspect, a.Target); break;
                    case PlanActionKind.Present: c.Present(a.Suspect, a.Target); break;
                    case PlanActionKind.Link: c.Link(a.Target, a.Second); break;
                }
            }
            router.Push(ctx.Screens.caseScreen);
            yield return Until(() => router.Top is CaseScreen);
            yield return Frames(3);
            yield return Shoot("02_scene");

            var talkedTo = c.State.Transcript.GroupBy(t => t.Suspect).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? c.Data.Suspects[0].Id;
            ((CaseScreen)router.Top).OpenSuspect(talkedTo);
            yield return Until(() => router.Top is SuspectScreen);
            yield return Frames(3);
            yield return Shoot("03_interrogation");
            router.Pop();
            yield return null;

            Click(Find<Button>(router.Top, "Tab_board"));
            yield return Frames(3);
            yield return Shoot("04_board");

            router.PopTo<TitleScreen>();
            ctx.CloseCase();
            router.Push(ctx.Screens.morningEdition);
            yield return Until(() => router.Top is MorningEditionScreen me && me.Pick != null);
            yield return Frames(3);
            yield return Shoot("05_morning_edition");
            router.Pop();
            router.Push(ctx.Screens.study);
            yield return Frames(3);
            yield return Shoot("06_study");
        }

        private IEnumerator Shoot(string name)
        {
            var canvas = _boot.Router.GetComponentInParent<Canvas>();
            foreach (var (w, h, scale, insets) in Sizes)
            {
                var path = Path.Combine(StoreDir, $"{name}_{w * scale}x{h * scale}.jpg");
                yield return UiCapture.Capture(canvas, w, h, scale, insets, path);
            }
        }

        private static string StoreDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "store", "assets", "screenshots"));

        private static T Find<T>(Component root, string name) where T : Component
        {
            var found = root.GetComponentsInChildren<T>(true).FirstOrDefault(x => x.name == name);
            Assert.IsNotNull(found, name);
            return found;
        }

        private static void Click(Button b) => b.onClick.Invoke();

        private static IEnumerator Frames(int n)
        {
            for (var i = 0; i < n; i++) yield return null;
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > 30f) Assert.Fail("timed out");
                yield return null;
            }
        }
    }
}
