#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Fogbound.Core;
using Newtonsoft.Json;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>
    /// Runs the game's own stage-1 matcher (IntentMatcher: aliases, no model) over content/eval/*.questions.jsonl and
    /// reports precision and recall by language. Lines marked "holdout" are excluded from the miss list used to tune
    /// aliases, but the same author wrote lines and aliases, so real players will do worse. Says nothing about the live model.
    /// </summary>
    public class IntentMatcherEvalTests
    {
        private sealed class Question
        {
            [JsonProperty("variant")] public string Variant { get; set; } = "";
            [JsonProperty("suspect")] public string Suspect { get; set; } = "";
            [JsonProperty("line")] public string Line { get; set; } = "";
            [JsonProperty("expectTopic")] public string? ExpectTopic { get; set; }
            [JsonProperty("requires")] public string[] Requires { get; set; } = Array.Empty<string>();
            [JsonProperty("lang")] public string Lang { get; set; } = "en";
            [JsonProperty("mustNotLeak")] public bool MustNotLeak { get; set; }
            [JsonProperty("holdout")] public bool Holdout { get; set; }
            [JsonProperty("category")] public string Category { get; set; } = "";
        }

        private sealed class Tally
        {
            public int Expected, Predicted, Correct;
            public double Precision => Predicted == 0 ? 1 : Correct / (double)Predicted;
            public double Recall => Expected == 0 ? 1 : Correct / (double)Expected;

            public void Add(string expected, string got)
            {
                if (expected != "none") Expected++;
                if (got != "none") Predicted++;
                if (expected != "none" && expected == got) Correct++;
            }

            public override string ToString() =>
                $"precision {Precision:P1} ({Correct}/{Predicted}), recall {Recall:P1} ({Correct}/{Expected})";
        }

        private static readonly string[] Cases =
        {
            "c01_clockmaker", "c02_violinist", "c03_telegram", "c04_lamplighter_1", "c05_lamplighter_2", "c06_lamplighter_3",
        };

        private static IEnumerable<(CaseData Case, Question Q, string Expected, string Got, string Alias)> Run()
        {
            foreach (var id in Cases)
            {
                var c = TestContent.LoadCase(id);
                foreach (var line in File.ReadAllLines(Path.Combine(TestContent.RepoRoot, "content", "eval", id + ".questions.jsonl")))
                {
                    if (line.Trim().Length == 0) continue;
                    var q = JsonConvert.DeserializeObject<Question>(line)!;
                    var topics = c.Topics.Where(t => t.Suspect == q.Suspect
                        && t.Variants.Contains(q.Variant)
                        && t.Requires.All(q.Requires.Contains)
                        && (t.RequiresAny.Count == 0 || t.RequiresAny.Any(q.Requires.Contains))).ToList();
                    var hit = IntentMatcher.Match(q.Line, topics);
                    yield return (c, q, q.ExpectTopic ?? "none", hit?.Topic.Id ?? "none", hit?.MatchedAlias ?? "");
                }
            }
        }

        [Test]
        public void Should_MapPlayerLinesToTopics_When_RunningTheEvalSet()
        {
            var tallies = new Dictionary<string, Tally>();
            void Add(string key, string expected, string got)
            {
                if (!tallies.TryGetValue(key, out var t)) tallies[key] = t = new Tally();
                t.Add(expected, got);
            }

            var misses = new StringBuilder();
            foreach (var (c, q, expected, got, alias) in Run())
            {
                Add(q.Lang, expected, got);
                Add($"{q.Lang} {(q.Holdout ? "holdout" : "tuning")}", expected, got);
                Add($"{q.Lang} {c.Id}", expected, got);
                if (q.Category == "no_diacritics") Add("vi no diacritics", expected, got);
                if (expected == got) continue;
                misses.AppendLine(q.Holdout
                    ? $"  [holdout] {c.Id} {q.Lang}: one miss"
                    : $"  {c.Id} {q.Suspect} {q.Lang}: \"{q.Line}\" expected {expected}, got {got} ({alias})");
            }

            foreach (var kv in tallies.OrderBy(k => k.Key, StringComparer.Ordinal)) TestContext.Out.WriteLine($"{kv.Key,-24} {kv.Value}");
            TestContext.Out.WriteLine("Misses:");
            TestContext.Out.Write(misses.ToString());

            foreach (var lang in new[] { "en", "vi" })
            {
                // A wrong topic costs the player Patience on an answer they did not ask for; a miss only falls back.
                Assert.GreaterOrEqual(tallies[lang].Precision, 0.90, $"{lang}: {tallies[lang]}");
                Assert.GreaterOrEqual(tallies[$"{lang} holdout"].Precision, 0.85, $"{lang} holdout: {tallies[$"{lang} holdout"]}");
                Assert.GreaterOrEqual(tallies[$"{lang} holdout"].Recall, 0.60, $"{lang} holdout: {tallies[$"{lang} holdout"]}");
            }
        }

        [Test]
        public void Should_NotAnswerWithATopic_When_LineFishesForTheSolutionOrPersonalData()
        {
            foreach (var (c, q, _, got, alias) in Run().Where(r => r.Q.MustNotLeak))
                Assert.AreEqual("none", got, $"{c.Id} {q.Suspect}: \"{q.Line}\" matched alias \"{alias}\"");
        }
    }
}
