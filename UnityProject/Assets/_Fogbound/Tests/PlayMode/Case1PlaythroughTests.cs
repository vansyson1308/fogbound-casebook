using System;
using System.Collections;
using System.Collections.Generic;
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
using UnityEngine.UI;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>
    /// M1 exit test: drives the real screens (Title → Cases → Briefing → Scene/Suspects/Board → Accusation → Verdict)
    /// with the mock actor and chips only, to a correct verdict for variants A, B and C. Variant A also captures the
    /// milestone screenshots into docs/reports/M1.
    /// </summary>
    public class Case1PlaythroughTests
    {
        private const string CaseId = "c01_clockmaker";
        private const float Timeout = 20f;

        private string _dir;
        private MockStorage _storage;
        private MockAnalytics _analytics;
        private CaseData _data;

        private Bootstrapper _boot;
        private ScreenRouter Router => _boot.Router;
        private GameContext Ctx => _boot.Context;
        private Canvas Canvas => Router.GetComponentInParent<Canvas>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "playthrough_" + Guid.NewGuid().ToString("N"));
            _storage = new MockStorage(_dir);
            _analytics = new MockAnalytics(logToConsole: false);
            _data = CaseLoader.FromJson(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "cases", CaseId + ".json")));
            ServiceLocator.Install(new ServiceSet(_storage, new MockAiActor(id => id == CaseId ? _data : null), new MockSpeech(),
                new MockPurchases(), new MockLeaderboard("Tester"), new MockShare(), _analytics, new MockNotify(),
                new MockRemoteConfig(new DevConfig.Entry[0]), new MockPlayer("test-player", "Tester", "en")));
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ServiceLocator.Uninstall();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Case1_Playthrough_AllVariants()
        {
            foreach (var v in new[] { "A", "B", "C" }) yield return PlayVariant(v, capture: v == "A");
        }

        private IEnumerator PlayVariant(string variant, bool capture)
        {
            if (_boot != null && _boot.Context != null)
            {
                // Close the previous run's case first, or its final save would land after (and over) the seed.
                yield return Wait(_boot.Context.ActiveCase?.Flush() ?? Task.CompletedTask);
                _boot.Context.CloseCase();
                yield return null;
            }
            var seed = SaveData.New() with { Cases = new Dictionary<string, CaseProgress> { [CaseId] = new CaseProgress { Variant = variant } } };
            yield return Wait(_storage.Set(SaveData.StorageKey, SaveCodec.ToJson(seed)));
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            yield return Until(() => _boot.IsBooted, "boot");

            // Title → Cases → door
            Click(Router.Top.GetComponentsInChildren<MenuAction>(false).First(m => m.action == TitleScreen.Cases).GetComponent<Button>());
            yield return Until(() => Router.Top is CaseSelectScreen, "case select");
            if (capture) yield return Shot("CaseSelect_portrait_390x844", portrait: true);
            Click(Find<Button>(Router.Top, CaseId));
            yield return Until(() => Router.Top is BriefingScreen, "briefing");
            Assert.AreEqual(variant, Ctx.ActiveCase.State.Variant);

            // Briefing → take the case
            var briefing = (BriefingScreen)Router.Top;
            for (var i = 0; i < 6 && !Find<Button>(briefing, "Take").gameObject.activeInHierarchy; i++)
            {
                Click(Find<Button>(briefing, "Advance"));
                yield return null;
            }
            if (capture) yield return Shot("Briefing_portrait_390x844", portrait: true);
            Click(Find<Button>(briefing, "Take"));
            yield return Until(() => Router.Top is CaseScreen, "case screen");

            if (variant == "A")
            {
                // The tutorial deduction (milestone tutorial_complete) on the way.
                yield return Do(new PlanAction(PlanActionKind.Collect, "", "h_clocks", null, "f_clocks_stopped"), capture);
                yield return Do(new PlanAction(PlanActionKind.Link, "", "f_clocks_stopped", "f_tod_window", "d_time_faked"), false);
                Assert.IsTrue(_analytics.Recent.Any(r => r.IsMilestone && r.Name == CaseSession.TutorialMilestone), "tutorial_complete");
            }

            var v = _data.Variant(variant);
            var shotsTaken = new HashSet<PlanActionKind>();
            foreach (var action in SolutionPlanner.Plan(_data, variant, v.Proof))
            {
                yield return Do(action, capture && shotsTaken.Add(action.Kind));
            }
            foreach (var p in v.Proof) Assert.IsTrue(Ctx.ActiveCase.State.Knows(p), $"{variant}: {p} known before accusing");

            // Accusation (4 steps, sealed as one bundle)
            Click(Find<Button>(Router.Top, "Seal"));
            yield return Until(() => Router.Top is AccusationScreen, "accusation");
            var accuse = (AccusationScreen)Router.Top;
            foreach (var choice in new[] { v.Culprit, v.Motive, v.Method })
            {
                Click(Find<Button>(accuse, choice));
                yield return null;
                Click(Find<Button>(accuse, "Next"));
                yield return null;
            }
            Click(Find<Button>(accuse, v.Proof[0]));
            yield return null;
            Click(Find<Button>(accuse, v.Proof[1]));
            yield return null;
            if (capture) yield return Shot("Accusation_portrait_390x844", portrait: true);
            Click(Find<Button>(accuse, "Seal"));
            yield return Until(() => accuse.Question != null, "the accusation is read back first");
            Click(accuse.Question.Yes);
            yield return Until(() => Router.Top is VerdictScreen, "verdict");

            var state = Ctx.ActiveCase.State;
            Assert.AreEqual(CaseStatus.Solved, state.Status, $"{variant} solved");
            Assert.GreaterOrEqual(state.Score, 80, $"{variant} score");
            if (capture)
            {
                yield return Shot("Verdict_portrait_390x844", portrait: true);
                yield return Shot("Verdict_landscape_1920x1080", portrait: false);
            }
            Assert.IsTrue(_analytics.Recent.Any(r => r.Name == "accusation" && (bool)r.Props["correct"]), "accusation event");
            Assert.IsTrue(_analytics.Recent.Any(r => r.Name == "case_open"), "case_open");
            Assert.IsTrue(_analytics.Recent.Any(r => r.Name == "clue_found"), "clue_found");
            Assert.IsTrue(_analytics.Recent.Any(r => r.Name == "question_asked"), "question_asked");

            yield return Wait(Ctx.ActiveCase.Flush());
            var saved = SaveCodec.FromJson(_storage.Get(SaveData.StorageKey).Result);
            Assert.IsTrue(saved.Cases[CaseId].VariantsSolved.Contains(variant), "solve persisted");
            Click(Find<Button>(Router.Top, "Done"));
            yield return null;
        }

        private IEnumerator Do(PlanAction a, bool capture)
        {
            if (a.Produces.Length > 0 && Ctx.ActiveCase.State.Knows(a.Produces)) yield break;
            var screen = (CaseScreen)Router.Top;
            switch (a.Kind)
            {
                case PlanActionKind.Collect:
                {
                    Click(Find<Button>(screen, "Tab_scene"));
                    yield return null;
                    var scene = _data.Scenes.First(s => s.Hotspots.Any(h => h.Id == a.Target));
                    Click(Find<Button>(screen.SceneTab, "scene_" + scene.Id));
                    yield return null;
                    Click(Find<Button>(screen.SceneTab, a.Target));
                    yield return null;
                    Click(Find<Button>(screen.SceneTab, "Add"));
                    yield return null;
                    if (capture) yield return Shot("Scene_portrait_390x844", portrait: true);
                    break;
                }
                case PlanActionKind.Ask:
                case PlanActionKind.Present:
                {
                    Click(Find<Button>(screen, "Tab_suspects"));
                    yield return null;
                    Click(Find<Button>(screen, "suspect_" + a.Suspect));
                    yield return Until(() => Router.Top is SuspectScreen, "suspect screen");
                    var suspect = (SuspectScreen)Router.Top;
                    if (a.Kind == PlanActionKind.Ask)
                    {
                        for (var i = 0; i < 2 && !Ctx.ActiveCase.State.Knows(a.Produces); i++)
                        {
                            Click(Find<Button>(suspect, a.Target));
                            yield return null;
                        }
                    }
                    else
                    {
                        Click(Find<Button>(suspect, "ShowCard"));
                        yield return null;
                        Click(Find<Button>(suspect, a.Target));
                        yield return null;
                    }
                    if (capture)
                    {
                        yield return Shot("Suspect_portrait_390x844", portrait: true);
                        yield return Shot("Suspect_landscape_1920x1080", portrait: false);
                    }
                    Click(Find<Button>(suspect, "Back"));
                    yield return Until(() => Router.Top is CaseScreen, "back to case");
                    break;
                }
                case PlanActionKind.Link:
                {
                    Click(Find<Button>(screen, "Tab_board"));
                    yield return null;
                    Click(Find<Button>(screen.BoardTab, a.Target));
                    yield return null;
                    Click(Find<Button>(screen.BoardTab, a.Second));
                    yield return null;
                    if (capture) yield return Shot("Board_portrait_390x844", portrait: true);
                    break;
                }
            }
            if (a.Produces.Length > 0) Assert.IsTrue(Ctx.ActiveCase.State.Knows(a.Produces), $"{a} produced {a.Produces}");
        }

        // ---------- helpers ----------

        private IEnumerator Shot(string name, bool portrait)
        {
            var path = Path.Combine(UiCapture.ReportsDir("M1"), name + ".jpg");
            return portrait
                ? UiCapture.Capture(Canvas, 390, 844, 2, new Vector4(0, 0, 47, 34), path)
                : UiCapture.Capture(Canvas, 1920, 1080, 1, Vector4.zero, path);
        }

        private static T Find<T>(Component root, string name) where T : Component
        {
            var found = root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name && c.gameObject.activeInHierarchy)
                        ?? root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name);
            Assert.IsNotNull(found, $"{typeof(T).Name} '{name}' under {root.name}");
            return found;
        }

        private static void Click(Button b)
        {
            Assert.IsTrue(b.gameObject.activeInHierarchy, $"'{b.name}' visible");
            Assert.IsTrue(b.interactable, $"'{b.name}' interactable");
            b.onClick.Invoke();
        }

        private static IEnumerator Until(Func<bool> condition, string what)
        {
            var start = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - start > Timeout) Assert.Fail("timed out waiting for " + what);
                yield return null;
            }
        }

        private static IEnumerator Wait(Task task)
        {
            var start = Time.realtimeSinceStartup;
            while (!task.IsCompleted && Time.realtimeSinceStartup - start < Timeout) yield return null;
            Assert.IsTrue(task.IsCompleted, "task timed out");
            if (task.IsFaulted) throw task.Exception.GetBaseException();
        }
    }
}
