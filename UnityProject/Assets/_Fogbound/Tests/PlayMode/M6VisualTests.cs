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
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>
    /// M6 QC fixes on the real screens: tutorial beats close when the player moves on, toasts never share Hattie's band,
    /// Pressure cracks at 1/2/3, the Casebook card detail, and Vietnamese on every case screen (screenshots → docs/reports/M6).
    /// </summary>
    public class M6VisualTests
    {
        private const string CaseId = "c01_clockmaker";
        private const float Timeout = 20f;

        private string _dir;
        private MockStorage _storage;
        private CaseData _data;
        private Bootstrapper _boot;

        private ScreenRouter Router => _boot.Router;
        private GameContext Ctx => _boot.Context;
        private Canvas Canvas => Router.GetComponentInParent<Canvas>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "m6_" + Guid.NewGuid().ToString("N"));
            _storage = new MockStorage(_dir);
            _data = CaseLoader.FromJson(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "cases", CaseId + ".json")));
            ServiceLocator.Install(new ServiceSet(_storage, new MockAiActor(id => id == CaseId ? _data : null), new MockSpeech(),
                new MockPurchases(), new MockLeaderboard("Tester"), new MockShare(), new MockAnalytics(false), new MockNotify(),
                new MockRemoteConfig(new DevConfig.Entry[0]), new MockPlayer("m6-player", "Tester", "en")));
            yield break;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_boot != null && _boot.Context != null)
            {
                var flush = _boot.Context.ActiveCase?.Flush();
                if (flush != null) yield return Wait(flush);
                // Leave the next test (and the Editor) in English.
                var reset = _boot.Context.UpdateSettings(s => s with { Lang = "en" });
                yield return Wait(reset);
            }
            ServiceLocator.Uninstall();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Should_DismissTutorialAndStackToast_When_PlayerMovesOn()
        {
            yield return OpenCase(new CaseProgress { Variant = "A" }, new SettingsData());
            var screen = (CaseScreen)Router.Top;
            Assert.IsTrue(screen.Hattie.IsOpen, "tb_scene shows on case open");
            yield return Shot("Case_tutorial_portrait_390x844", true);

            Click(Find<Button>(screen, "Tab_board"));
            yield return null;
            Assert.IsFalse(screen.Hattie.IsOpen, "scene beat closes on the Board tab");
            Click(Find<Button>(screen, "Tab_scene"));
            yield return null;
            Assert.IsFalse(screen.Hattie.IsOpen, "a dismissed beat does not come back");
            CollectionAssert.Contains(Ctx.ActiveCase.TutorialShown.ToList(), "tb_scene");

            // A hint bubble and a toast at once: different bands, toast drawn above.
            screen.ShowHint(1);
            screen.ToastView.Show("A deduction! Crane says he went home at ten, but he took a cab to Fleet Street at 10:52.", 60f);
            yield return null;
            yield return null;
            AssertSeparate(screen);
            yield return Shot("Case_toast_hint_portrait_390x844", true);
            yield return Shot("Case_toast_hint_landscape_1920x1080", false);
            AssertSeparate(screen);
            screen.Hattie.Hide();
            yield return Shot("Case_portrait_390x844", true);
            yield return Shot("Case_landscape_1920x1080", false);
        }

        [UnityTest]
        public IEnumerator Should_ShowCardDetail_When_CasebookCardTapped()
        {
            yield return OpenCase(new CaseProgress { Variant = "A", TutorialShown = AllBeats() }, new SettingsData());
            var c = Ctx.ActiveCase;
            Assert.IsTrue(c.Collect("h_clocks").Ok);
            Assert.IsTrue(c.Link("f_clocks_stopped", "f_tod_window").Made);
            var screen = (CaseScreen)Router.Top;
            Click(Find<Button>(screen, "Tab_casebook"));
            yield return null;
            Click(Find<CardView>(screen, "f_clocks_stopped").button);
            yield return null;
            Assert.IsTrue(screen.CardDetail.IsOpen, "detail open");
            var detail = screen.CardDetail;
            StringAssert.Contains(c.Session.Card("d_time_faked").Text.Substring(0, 12), detail.linked.text, "linked deduction listed");
            Assert.IsNotEmpty(detail.source.text);
            yield return Shot("CardDetail_portrait_390x844", true);
            yield return Shot("CardDetail_landscape_1920x1080", false);

            Click(detail.star);
            yield return null;
            CollectionAssert.Contains(c.State.Starred.ToList(), "f_clocks_stopped", "star from the detail");

            var before = c.State.Transcript.Count;
            Click(Find<Button>(detail, "show_pymm"));
            yield return Until(() => Router.Top is SuspectScreen, "suspect screen");
            Assert.AreEqual(before + 1, c.State.Transcript.Count, "card presented");
            Assert.AreEqual(TurnSource.Present, c.State.Transcript.Last().Source);
        }

        [UnityTest]
        public IEnumerator Should_RenderVietnameseAndCracks_When_LanguageViAndPressureHigh()
        {
            var progress = new CaseProgress
            {
                Variant = "A",
                Cards = _data.Reports.ToArray(), // a resumed case (an empty one starts fresh)
                TutorialShown = AllBeats(),
                Pressure = new Dictionary<string, int> { ["lottie"] = 1, ["pymm"] = 2, ["crane"] = 3 },
            };
            yield return OpenCase(progress, new SettingsData { Lang = "vi" });
            Assert.AreEqual("vi", Ctx.Loc.Lang);
            var screen = (CaseScreen)Router.Top;
            var c = Ctx.ActiveCase;
            Assert.IsTrue(c.Collect("h_clocks").Ok);
            Assert.IsTrue(c.Link("f_clocks_stopped", "f_tod_window").Made);
            AssertNoMissingGlyphs(screen);

            foreach (var (suspect, cracks) in new[] { ("lottie", 1), ("pymm", 2), ("crane", 3) })
            {
                Click(Find<Button>(screen, "Tab_suspects"));
                yield return null;
                Click(Find<Button>(screen, "suspect_" + suspect));
                yield return Until(() => Router.Top is SuspectScreen, "suspect screen");
                var s = (SuspectScreen)Router.Top;
                yield return null;
                var shown = s.GetComponentsInChildren<Image>(true).Count(i => i.name.StartsWith("Crack") && i.enabled && i.gameObject.activeInHierarchy);
                Assert.AreEqual(cracks, shown, $"{suspect}: cracks at Pressure {cracks}");
                if (suspect == "crane")
                {
                    yield return Shot("Suspect_pressure3_vi_portrait_390x844", true);
                    yield return Shot("Suspect_vi_landscape_1920x1080", false);
                }
                AssertNoMissingGlyphs(s);
                Click(Find<Button>(s, "Back"));
                yield return Until(() => Router.Top is CaseScreen, "back to case");
            }

            Click(Find<Button>(screen, "Tab_casebook"));
            yield return null;
            AssertNoMissingGlyphs(screen);
            yield return Shot("Casebook_vi_portrait_390x844", true);
            yield return Shot("Casebook_vi_landscape_1920x1080", false);
            screen.ShowCardDetail("d_time_faked");
            yield return null;
            AssertNoMissingGlyphs(screen);
            yield return Shot("CardDetail_vi_portrait_390x844", true);
            screen.CardDetail.Hide();

            // Solve variant A through the engine, then accuse on the real screen for the VI verdict.
            var v = _data.Variant("A");
            foreach (var a in SolutionPlanner.Plan(_data, "A", v.Proof)) Execute(c, a);
            Click(Find<Button>(screen, "Seal"));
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
            AssertNoMissingGlyphs(accuse);
            yield return Shot("Accusation_vi_portrait_390x844", true);
            yield return Shot("Accusation_vi_landscape_1920x1080", false);
            Click(Find<Button>(accuse, "Seal"));
            yield return Until(() => Router.Top is VerdictScreen, "verdict");
            Assert.AreEqual(CaseStatus.Solved, c.State.Status);
            AssertNoMissingGlyphs(Router.Top);
            yield return Shot("Verdict_vi_portrait_390x844", true);
            yield return Shot("Verdict_vi_landscape_1920x1080", false);
        }

        // ---------- helpers ----------

        private IEnumerator OpenCase(CaseProgress progress, SettingsData settings)
        {
            var seed = SaveData.New() with { Settings = settings, Cases = new Dictionary<string, CaseProgress> { [CaseId] = progress } };
            yield return Wait(_storage.Set(SaveData.StorageKey, SaveCodec.ToJson(seed)));
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            yield return Until(() => _boot.IsBooted, "boot");
            if (Ctx.Settings.Lang != settings.Lang) yield return Wait(Ctx.UpdateSettings(s => s with { Lang = settings.Lang }));

            Click(Router.Top.GetComponentsInChildren<MenuAction>(false).First(m => m.action == TitleScreen.Cases).GetComponent<Button>());
            yield return Until(() => Router.Top is CaseSelectScreen, "case select");
            Click(Find<Button>(Router.Top, CaseId));
            yield return Until(() => Router.Top is BriefingScreen || Router.Top is CaseScreen, "briefing");
            if (Router.Top is BriefingScreen briefing)
            {
                for (var i = 0; i < 6 && !Find<Button>(briefing, "Take").gameObject.activeInHierarchy; i++)
                {
                    Click(Find<Button>(briefing, "Advance"));
                    yield return null;
                }
                Click(Find<Button>(briefing, "Take"));
            }
            yield return Until(() => Router.Top is CaseScreen, "case screen");
            yield return null;
        }

        private IReadOnlyList<string> AllBeats() => _data.TutorialBeats.Select(b => b.Id).ToArray();

        private static void Execute(CaseController c, PlanAction a)
        {
            if (a.Produces.Length > 0 && c.State.Knows(a.Produces)) return;
            switch (a.Kind)
            {
                case PlanActionKind.Collect: c.Collect(a.Target); break;
                case PlanActionKind.Ask:
                    for (var i = 0; i < 2 && !c.State.Knows(a.Produces); i++) c.AskTopic(a.Suspect, a.Target);
                    break;
                case PlanActionKind.Present: c.Present(a.Suspect, a.Target); break;
                case PlanActionKind.Link: c.Link(a.Target, a.Second); break;
            }
            if (a.Produces.Length > 0) Assert.IsTrue(c.State.Knows(a.Produces), $"{a} produced {a.Produces}");
        }

        private static void AssertSeparate(CaseScreen screen)
        {
            var toast = screen.ToastView.panel.GetComponent<RectTransform>();
            var bubble = screen.Hattie.panel.GetComponent<RectTransform>();
            var (tb, tt) = Span(toast);
            var (bb, bt) = Span(bubble);
            Assert.IsTrue(tb >= bt || tt <= bb, $"toast [{tb:0},{tt:0}] overlaps bubble [{bb:0},{bt:0}]");
        }

        private static (float bottom, float top) Span(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return (corners[0].y, corners[1].y);
        }

        /// <summary>Every visible label renders each character with a real glyph (no tofu) in the active language.</summary>
        private static void AssertNoMissingGlyphs(Component root)
        {
            foreach (var t in root.GetComponentsInChildren<TMP_Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                t.ForceMeshUpdate();
                var info = t.textInfo;
                for (var i = 0; i < info.characterCount; i++)
                {
                    var ch = info.characterInfo[i];
                    if (char.IsWhiteSpace(ch.character) || char.GetUnicodeCategory(ch.character) == System.Globalization.UnicodeCategory.Format || ch.elementType != TMP_TextElementType.Character) continue;
                    Assert.IsTrue(ch.textElement != null && ch.textElement.glyphIndex != 0,
                        $"{t.name}: '{ch.character}' (U+{(int)ch.character:X4}) missing in \"{t.text}\"");
                }
            }
        }

        private IEnumerator Shot(string name, bool portrait)
        {
            var path = Path.Combine(UiCapture.ReportsDir("M6"), name + ".jpg");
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
