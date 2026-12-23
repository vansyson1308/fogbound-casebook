#nullable enable
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>
    /// Case × variant × language, suggested questions only: the case is solved, and every string shown on the way resolves
    /// in that language's own table (a missing key would show English in the Vietnamese game).
    /// </summary>
    public class LocalizedPathTests
    {
        private static readonly Dictionary<string, IReadOnlyDictionary<string, string>> Tables = new Dictionary<string, IReadOnlyDictionary<string, string>>();

        [TestCaseSource(typeof(ContentCases), nameof(ContentCases.Paths))]
        public void Should_ShowOnlyTranslatedText_When_SolvingWithChipsOnly(string caseId, string variant, string lang)
        {
            var c = ContentCases.Get(caseId);
            var v = c.Variant(variant)!;
            var s = CaseSession.Start(c, variant);
            Play.Execute(s, SolutionPlanner.Plan(c, variant, SolutionPlanner.SolutionTargets(c, variant)));
            Assert.IsFalse(s.State.Transcript.Any(t => t.Source == TurnSource.Actor), "chips only");
            var keys = ShellKeys(c, variant).Concat(StateKeys(s)).ToList();
            Assert.IsTrue(s.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]).Correct);
            AssertResolves(c, lang, keys);
        }

        [TestCaseSource(typeof(ContentCases), nameof(ContentCases.Paths))]
        public void Should_ShowOnlyTranslatedText_When_AskingAndShowingEverything(string caseId, string variant, string lang)
        {
            var c = ContentCases.Get(caseId);
            var known = UnlockGraph.Reachable(c, variant).Known.ToArray();
            var s = CaseSession.Resume(c, CaseSession.Start(c, variant).State with
            {
                Cards = known,
                Patience = c.Suspects.ToDictionary(x => x.Id, x => 10000), // more questions than any real player has
            });
            foreach (var x in c.Suspects)
            {
                foreach (var card in known) Assert.IsTrue(s.Present(x.Id, card).Ok);
                foreach (var t in s.AvailableTopics(x.Id))
                {
                    s.AskTopic(x.Id, t.Id);
                    s.AskTopic(x.Id, t.Id);
                }
            }
            AssertResolves(c, lang, StateKeys(s).ToList());
        }

        // ---------- what the screens read ----------

        private static IEnumerable<string> ShellKeys(CaseData c, string variant)
        {
            yield return StringKeys.CaseTitle(c.Id);
            yield return StringKeys.CaseHeadline(c.Id);
            yield return StringKeys.CaseSummary(c.Id);
            for (var i = 0; i < c.Public.Briefing.Count; i++) yield return StringKeys.CaseBriefing(c.Id, i);
            if (c.HattieOpener != null) yield return StringKeys.HattieOpener(c.Id);
            foreach (var scene in c.Scenes)
            {
                yield return StringKeys.SceneTitle(scene.Id);
                foreach (var h in scene.Hotspots.Where(h => h.Text != null)) yield return StringKeys.HotspotText(scene.Id, h.Id);
            }
            foreach (var x in c.Suspects)
            {
                yield return StringKeys.SuspectName(x.Id);
                yield return StringKeys.SuspectRole(x.Id);
                for (var i = 0; i < x.FallbackLines.Count; i++) yield return StringKeys.SuspectFallback(x.Id, i);
            }
            foreach (var m in c.Accusation.Motives) yield return StringKeys.Motive(m.Id);
            foreach (var m in c.Accusation.Methods) yield return StringKeys.Method(m.Id);
            yield return StringKeys.Confession(variant);
            if (c.Reveal.TryGetValue(variant, out var steps))
                for (var i = 0; i < steps.Count; i++) yield return StringKeys.RevealStep(variant, i);
            foreach (var b in c.TutorialBeats)
            {
                if (b.Text != null) yield return StringKeys.TutorialText(b.Id);
                if (b.Placeholder != null) yield return StringKeys.TutorialPlaceholder(b.Id);
            }
        }

        private static IEnumerable<string> StateKeys(CaseSession s)
        {
            foreach (var x in s.Suspects)
                foreach (var t in s.AvailableTopics(x.Id)) yield return StringKeys.TopicLabel(t.Id);
            foreach (var id in s.State.Cards)
            {
                yield return s.Card(id)!.TextKey;
                if (s.Case.Fact(id) is { } f) yield return StringKeys.FactText(f, s.State.Variant);
            }
            foreach (var e in s.State.Transcript)
            {
                Assert.IsNotNull(e.AnswerKey, $"{s.Case.Id}/{s.State.Variant}: {e.Suspect} {e.Source} {e.TopicId}{e.CardId} has no localisation key");
                yield return e.AnswerKey!;
                if (e.QuestionKey != null) yield return e.QuestionKey;
            }
        }

        private static void AssertResolves(CaseData c, string lang, IEnumerable<string> keys)
        {
            var table = Table(lang, c.Id);
            var ui = Table(lang, "ui");
            var en = Table("en", c.Id);
            foreach (var key in keys.Distinct())
            {
                var source = key.StartsWith("ui.") ? ui : table;
                Assert.IsTrue(source.TryGetValue(key, out var text), $"{lang} {c.Id}: missing {key}");
                Assert.IsFalse(string.IsNullOrWhiteSpace(text), $"{lang} {c.Id}: empty {key}");
                Assert.AreNotEqual(key, text, $"{lang} {c.Id}: raw key");
                Assert.IsFalse(text!.StartsWith("TODO"), $"{lang} {c.Id}: untranslated {key}");
                // Names and one-word labels may match; a sentence may not.
                if (lang != "en" && !key.EndsWith(".name") && en.TryGetValue(key, out var english) && english.Length > 24)
                    Assert.AreNotEqual(english, text, $"{lang} {c.Id}: still English {key}");
            }
        }

        private static IReadOnlyDictionary<string, string> Table(string lang, string id)
        {
            var key = lang + "/" + id;
            if (!Tables.TryGetValue(key, out var t)) Tables[key] = t = TestContent.StringTable(lang, id)!;
            Assert.IsNotNull(t, $"no {key} table");
            return t;
        }
    }
}
