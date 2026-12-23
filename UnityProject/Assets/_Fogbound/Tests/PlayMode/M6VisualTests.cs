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
    /// M7: the portrait stays inside its frame, cracks stay off the face, the case title fits (→ docs/reports/M7).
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
                Assert.AreEqual(cracks, s.Portrait.CrackLevel, $"{suspect}: cracks at Pressure {cracks}");
                // Either the B13 overlay or the procedural hairlines, never both; the old red lines are gone.
                Assert.AreEqual(s.Portrait.CracksFromArt ? 0 : cracks, s.Portrait.Hairlines, $"{suspect}: hairlines");
                Assert.IsFalse(s.GetComponentsInChildren<Image>(false).Any(i => i.name.Length == 6 && i.name.StartsWith("Crack")), "pre-M7 red lines hidden");
                yield return Shot($"Suspect_pressure{cracks}_vi_portrait_390x844", true, "M7");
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
            yield return Until(() => accuse.Question != null, "the accusation is read back first");
            Click(accuse.Question.Yes);
            yield return Until(() => Router.Top is VerdictScreen, "verdict");
            Assert.AreEqual(CaseStatus.Solved, c.State.Status);
            AssertNoMissingGlyphs(Router.Top);
            yield return Shot("Verdict_vi_portrait_390x844", true);
            yield return Shot("Verdict_vi_landscape_1920x1080", false);
        }

        /// <summary>Window sizes in canvas units: the frame at 390×844, 360×640, 411×960 (narrowest), 1920×1080 and 844×390.</summary>
        private static readonly Vector2[] FrameSizes =
        {
            new Vector2(411, 488), new Vector2(454, 467), new Vector2(396, 543), new Vector2(642, 583), new Vector2(629, 487),
        };

        private static readonly string[] Chapter1Portraits =
        {
            "char_c01_crane", "char_c01_lottie", "char_c01_pymm", "char_c02_ashby", "char_c02_reek", "char_c02_rosa",
            "char_c03_clara", "char_c03_dunmore", "char_c03_prentice", // also every Pack 1 and Christmas stand-in
        };

        [UnityTest]
        public IEnumerator Should_KeepPortraitInFrameAndCracksOffFace_When_AnyChapter1Portrait()
        {
            yield return OpenCase(new CaseProgress { Variant = "A", TutorialShown = AllBeats() }, new SettingsData());
            var s = ((CaseScreen)Router.Top).OpenSuspect("crane");
            yield return null;
            var view = s.Portrait;
            var frame = (RectTransform)view.transform;
            Assert.AreEqual(0, view.CrackLevel, "glass intact at Pressure 0");
            Assert.IsNotNull(view.window.GetComponent<RectMask2D>(), "portrait is clipped");
            Assert.AreSame(view.window, view.front.transform.parent);
            Assert.AreSame(view.window, view.back.transform.parent);
            Assert.Less(view.window.GetSiblingIndex(), view.edge.transform.GetSiblingIndex(), "card edge drawn over the portrait");
            yield return Shot("Suspect_pressure0_portrait_390x844", true, "M7");
            yield return Shot("Suspect_pressure0_landscape_1920x1080", false, "M7");

            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
            foreach (var id in Chapter1Portraits)
            {
                foreach (var mood in new[] { "neutral", "nervous", "angry", "broken" })
                {
                    var sprite = Ctx.Art.Get($"{id}_{mood}");
                    Assert.IsNotNull(sprite, $"{id}_{mood}");
                    view.Show(sprite, true);
                    var alpha = Alpha($"{id}_{mood}");
                    var headroom = alpha.Top / (float)alpha.Height;
                    Assert.That(headroom, Is.InRange(0.04f, 0.12f), $"{id}_{mood}: headroom (about 8 %)");
                    foreach (var size in FrameSizes)
                    {
                        frame.sizeDelta = size;
                        view.Layout();
                        var glass = view.window.rect;
                        Assert.AreEqual(size.x - 96, glass.width, 0.5f, "opening = frame minus the 48-unit card border");
                        Assert.AreEqual(size.y - 96, glass.height, 0.5f);
                        var face = view.front.rectTransform;
                        Assert.AreEqual(glass.height, face.rect.height, 0.5f, "fitted by height");
                        Assert.AreEqual(glass.height * 2f / 3f, face.rect.width, 0.5f, "not distorted");
                        Assert.AreEqual(glass.yMin, face.localPosition.y + face.rect.yMin, 0.5f, "stands on the frame's bottom edge");
                        foreach (var point in CrackPoints())
                        {
                            // From the glass corner to the pixel of the 768×1152 portrait behind that point.
                            var x = Mathf.FloorToInt((glass.width / glass.height / 2f - point.x) * alpha.Height + alpha.Width / 2f);
                            var y = Mathf.FloorToInt(point.y * alpha.Height);
                            Assert.IsFalse(alpha.Opaque(x, y), $"{id}_{mood} at {size}: crack over the portrait at {point}");
                        }
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator Should_FitEveryCaseTitle_When_PhoneIsNarrow()
        {
            yield return OpenCase(new CaseProgress { Variant = "A", TutorialShown = AllBeats() }, new SettingsData());
            var screen = (CaseScreen)Router.Top;
            var bar = (RectTransform)screen.TitleLabel.transform.parent.parent;
            foreach (var lang in new[] { "en", "vi" })
            {
                if (Ctx.Settings.Lang != lang) yield return Wait(Ctx.UpdateSettings(st => st with { Lang = lang }));
                foreach (var size in new[] { TextSizes.Small, TextSizes.Medium, TextSizes.Large })
                {
                    yield return Wait(Ctx.UpdateSettings(st => st with { TextSize = size }));
                    // Canvas widths (CanvasScaler 1080×1920, match 0.5): 390×844, 360×800 and 360×640; then landscape phone and tablet.
                    foreach (var (width, landscape) in new[] { (979f, false), (966f, false), (1080f, false), (1882f, true), (1663f, true) })
                    {
                        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 1f);
                        bar.sizeDelta = new Vector2(width, 140);
                        screen.LayoutTopBar(landscape);
                        LayoutRebuilder.ForceRebuildLayoutImmediate(bar);
                        foreach (var title in CaseTitles(lang))
                        {
                            screen.TitleLabel.text = title;
                            screen.TitleLabel.ForceMeshUpdate(true);
                            var what = $"{lang}/{size} '{title}' at {width}";
                            Assert.IsFalse(screen.TitleLabel.isTextTruncated, what + ": ellipsis");
                            Assert.GreaterOrEqual(screen.TitleLabel.fontSize, CaseScreen.TitleMinSize - 0.1f, what + ": below 12 pt");
                            Assert.LessOrEqual(screen.TitleLabel.textInfo.lineCount, landscape ? 2 : 1, what + ": lines");
                        }
                    }
                }
                bar.anchorMin = new Vector2(0, 1);
                bar.anchorMax = new Vector2(1, 1);
                bar.sizeDelta = new Vector2(0, 140);
                yield return Wait(Ctx.UpdateSettings(st => st with { TextSize = TextSizes.Medium }));
                var titles = CaseTitles(lang).OrderBy(t => t.Length).ToArray();
                foreach (var (kind, title) in new[] { ("short", titles[0]), ("long", titles[titles.Length - 1]) })
                {
                    screen.TitleLabel.text = title;
                    yield return Shot($"Title_{kind}_{lang}_portrait_390x844", true, "M7");
                    yield return Shot($"Title_{kind}_{lang}_landscape_1920x1080", false, "M7");
                }
            }
        }

        // ---------- helpers ----------

        /// <summary>Every story and Morning Edition title, from the canonical string tables.</summary>
        private static string[] CaseTitles(string lang)
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "content", "strings", lang));
            return Directory.GetFiles(dir, "*.json")
                .SelectMany(f => Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(f)).Properties())
                .Where(p => p.Name.StartsWith("case.") && p.Name.EndsWith(".title") && p.Name.Split('.').Length == 3)
                .Select(p => (string)p.Value)
                .ToArray();
        }

        /// <summary>Points along every hairline, as (left, down) from the corner in fractions of the glass height.</summary>
        private static IEnumerable<Vector2> CrackPoints()
        {
            foreach (var line in GlassCracks.Cracks.SelectMany(state => state))
                for (var i = 1; i < line.Length; i++)
                    for (var t = 0f; t <= 1f; t += 0.1f)
                        yield return Vector2.Lerp(line[i - 1], line[i], t);
        }

        private sealed class AlphaMap
        {
            public Color32[] Pixels;
            public int Width, Height, Top;

            /// <summary>x, y from the top-left corner.</summary>
            public bool Opaque(int x, int y) =>
                x >= 0 && y >= 0 && x < Width && y < Height && Pixels[(Height - 1 - y) * Width + x].a > 32;
        }

        /// <summary>The source PNG's alpha (imported textures are not readable).</summary>
        private static AlphaMap Alpha(string id)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(Path.Combine(Application.dataPath, "_Fogbound", "Art", "Chars", id + ".png"))), id);
            var map = new AlphaMap { Pixels = tex.GetPixels32(), Width = tex.width, Height = tex.height };
            UnityEngine.Object.Destroy(tex);
            while (map.Top < map.Height && !Enumerable.Range(0, map.Width).Any(x => map.Opaque(x, map.Top))) map.Top++;
            return map;
        }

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

        private IEnumerator Shot(string name, bool portrait, string milestone = "M6")
        {
            var path = Path.Combine(UiCapture.ReportsDir(milestone), name + ".jpg");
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
