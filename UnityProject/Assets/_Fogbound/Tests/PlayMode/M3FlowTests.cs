using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fogbound.Core;
using Fogbound.Runtime;
using Fogbound.Services;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>
    /// M3 end to end on mock (offline) services: today's Morning Edition from the front page to the verdict and back
    /// to results, grid, stats, leaderboard and the reminder opt-in; then the Study (buy, place, Inkwell, library).
    /// </summary>
    public class M3FlowTests
    {
        private const float Timeout = 30f;
        private static readonly DateTime Today = new DateTime(2026, 11, 14, 9, 30, 0, DateTimeKind.Utc);

        private string _dir;
        private MockAnalytics _analytics;
        private MockNotify _notify;
        private MockShare _share;
        private Bootstrapper _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "m3_" + Guid.NewGuid().ToString("N"));
            _analytics = new MockAnalytics(false);
            _notify = new MockNotify();
            _share = new MockShare();
            ServiceLocator.Install(new ServiceSet(new MockStorage(_dir), new MockAiActor(_ => null), new MockSpeech(), new MockPurchases(),
                new MockLeaderboard("Hattie's reader"), _share, _analytics, _notify, new MockRemoteConfig(new DevConfig.Entry[0]),
                new MockPlayer("m3-player", "T", "en")));
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            yield return Until(() => _boot.IsBooted);
            _boot.Context.UtcNow = () => Today;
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
        public IEnumerator Should_PlayTodaysEditionToResults_When_SolvedWithChips()
        {
            var router = _boot.Router;
            Assert.Greater(_boot.Context.Cases.Minis.Count, 0, "minis ship in StreamingAssets");
            Click(Menu(TitleScreen.Morning));
            yield return Until(() => router.Top is MorningEditionScreen me && me.Pick != null && Find<Button>(me, "Play").gameObject.activeSelf);
            var edition = (MorningEditionScreen)router.Top;
            yield return Capture("MorningEdition_portrait_390x844.jpg", 390, 844);
            yield return Capture("MorningEdition_landscape_1920x1080.jpg", 1920, 1080);

            Click(Find<Button>(edition, "Play"));
            yield return Until(() => router.Top is CaseScreen);
            var daily = _boot.Context.ActiveCase;
            Assert.IsTrue(daily.IsDaily);
            Assert.AreEqual(edition.Pick.Variant, daily.State.Variant);

            // The daily is chips-only: the suspect screen has no free-text box.
            Click(Find<Button>(router.Top, "Tab_suspects"));
            yield return null;
            var firstSuspect = daily.Data.Suspects[0].Id;
            Click(Find<Button>(router.Top, "suspect_" + firstSuspect));
            yield return Until(() => router.Top is SuspectScreen);
            Assert.IsFalse(router.Top.GetComponentsInChildren<TMP_InputField>(true).First().gameObject.activeSelf, "no free text in the daily");
            router.Pop();
            yield return null;

            // Solve with the planner's chips/scene/board route, then accuse.
            var v = daily.Session.Variant;
            foreach (var a in SolutionPlanner.Plan(daily.Data, v.Id, v.Proof))
            {
                if (a.Produces.Length > 0 && daily.State.Knows(a.Produces)) continue;
                switch (a.Kind)
                {
                    case PlanActionKind.Collect: daily.Collect(a.Target); break;
                    case PlanActionKind.Ask:
                        for (var i = 0; i < 2 && !daily.State.Knows(a.Produces); i++) daily.AskTopic(a.Suspect, a.Target);
                        break;
                    case PlanActionKind.Present: daily.Present(a.Suspect, a.Target); break;
                    case PlanActionKind.Link: daily.Link(a.Target, a.Second); break;
                }
            }
            var result = daily.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]);
            Assert.IsTrue(result.Correct);
            router.Push(_boot.Context.Screens.verdict);
            yield return Until(() => daily.DailyResult != null);
            var verdict = router.Top;
            Assert.IsFalse(Find<Button>(verdict, "Reopen").gameObject.activeSelf, "one attempt: no reopen");
            Click(Find<Button>(verdict, "Done"));
            yield return Until(() => router.Top is MorningEditionScreen && Find<Button>(router.Top, "Share").gameObject.activeInHierarchy);

            var save = _boot.Context.Save.Current;
            var r = save.Daily.History[DailyScheduler.DateKey(Today)];
            Assert.IsTrue(r.Solved);
            Assert.AreEqual(Progression.DailyShillings, save.Shillings);
            Assert.IsTrue(_analytics.Recent.Any(e => e.Name == "daily_complete"));
            yield return Until(() => edition.NotifyShowing);
            yield return Capture("MorningEdition_notify_portrait_390x844.jpg", 390, 844);

            Click(Find<Button>(edition, "Yes"));
            yield return Until(() => _notify.Scheduled.ContainsKey(Reminders.EditionOut));
            yield return Capture("MorningEdition_results_portrait_390x844.jpg", 390, 844);
            yield return Capture("MorningEdition_results_landscape_1920x1080.jpg", 1920, 1080);
            Assert.IsTrue(_boot.Context.Save.Current.Notify.Enabled);

            Click(Find<Button>(edition, "Share"));
            yield return null;
            var grid = ShareText.Daily(r.Number, TimeSpan.FromSeconds(r.Seconds), 1, r.Clues, r.CluesTotal, r.Deductions, r.DeductionsTotal, r.Solved, r.Hints);
            StringAssert.Contains("⚖️✅", grid);
            Assert.AreEqual(3, Find<RectTransform>(edition, "Grid").GetComponentsInChildren<RectTransform>(false).Count(t => t.parent.name == "Grid"), "three icon rows on screen");
            foreach (var s in daily.Data.Suspects) StringAssert.DoesNotContain(s.Name, grid, "no names in the share grid");
            Assert.IsTrue(_analytics.Recent.Any(e => e.Name == "share" && Equals(e.Props["type"], "daily_grid")));
            Assert.IsNotEmpty(edition.GetComponentsInChildren<Transform>(false).Where(t => t.name.StartsWith("rank_")), "leaderboard lists the submission");
        }

        [UnityTest]
        public IEnumerator Should_BuyPlaceAndMoveInkwell_When_FurnishingTheStudy()
        {
            var ctx = _boot.Context;
            var solvedCase = ctx.Cases.Index[0].Id;
            var seeded = ctx.Save.Current with
            {
                Shillings = 50,
                Xp = 320,
                Cases = new Dictionary<string, CaseProgress>
                {
                    [solvedCase] = new CaseProgress { Variant = "A", Solved = true, Score = 88, Rank = Ranks.Inspector, VariantsSolved = new[] { "A" }, Status = "solved" },
                },
                Achievements = new[] { Fogbound.Core.Achievements.FirstCase },
            };
            var update = ctx.Save.Update(_ => seeded);
            yield return Until(() => update.IsCompleted);

            Click(Menu(TitleScreen.Office));
            yield return Until(() => _boot.Router.Top is StudyScreen);
            var study = (StudyScreen)_boot.Router.Top;
            Click(Find<Button>(study, "Slot_rug"));
            Assert.IsTrue(study.ShopOpen);
            yield return null;
            Click(Find<Transform>(study, "rug_persian").Find("Action").GetComponent<Button>());
            yield return Until(() => ctx.Save.Current.DecorOwned.Contains("rug_persian"));
            Assert.AreEqual(15, ctx.Save.Current.Shillings);
            yield return null;
            Click(Find<Transform>(study, "rug_persian").Find("Action").GetComponent<Button>());
            yield return Until(() => ctx.Save.Current.LastPlacedSlot == "rug");
            yield return null;
            Assert.AreEqual("Slot_rug", Find<RectTransform>(study, "Inkwell").parent.name, "Inkwell sits on the last placed item");
            Click(Find<Button>(study, "Close"));
            yield return Capture("Study_portrait_390x844.jpg", 390, 844);
            yield return Capture("Study_landscape_1920x1080.jpg", 1920, 1080);

            Click(Find<Button>(study, "Tab1"));
            yield return null;
            Assert.IsNotNull(study.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == solvedCase), "library lists the solved case");
            yield return Capture("Study_library_portrait_390x844.jpg", 390, 844);
            Click(Find<Button>(study, "Tab2"));
            yield return null;
            yield return Capture("Study_honours_portrait_390x844.jpg", 390, 844);
        }

        // ---------- helpers ----------

        private Canvas Canvas => _boot.Router.GetComponentInParent<Canvas>();

        private IEnumerator Capture(string file, int w, int h) =>
            UiCapture.Capture(Canvas, w, h, w > 1000 ? 1 : 2, w > 1000 ? Vector4.zero : new Vector4(0, 0, 47, 34), Path.Combine(UiCapture.ReportsDir("M3"), file));

        private Button Menu(string action) =>
            _boot.Router.Top.GetComponentsInChildren<MenuAction>(false).First(m => m.action == action).GetComponent<Button>();

        private static T Find<T>(Component root, string name) where T : Component
        {
            var found = root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name && c.gameObject.activeInHierarchy)
                        ?? root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name);
            Assert.IsNotNull(found, $"{typeof(T).Name} '{name}'");
            return found;
        }

        private static void Click(Button b)
        {
            Assert.IsTrue(b.gameObject.activeInHierarchy && b.interactable, $"'{b.name}' clickable");
            b.onClick.Invoke();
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
