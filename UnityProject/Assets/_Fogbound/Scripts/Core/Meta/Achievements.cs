#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>What the achievement rules need to know about the shipped content.</summary>
    public sealed record ContentFacts(IReadOnlyDictionary<string, int> ParByCase, IReadOnlyDictionary<string, int> VariantsByCase, int InkwellTotal);

    /// <summary>
    /// Local achievements (GDD §12), mapped 1:1 to Steam / Game Center later. Unlocks are stored in
    /// <see cref="SaveData.Achievements"/> at the moment they happen, because case progress is overwritten on reopen.
    /// </summary>
    public static class Achievements
    {
        public const string FirstCase = "first_case";
        public const string NoHintSolve = "no_hint_solve";
        public const string UnderPar = "under_par";
        public const string FullCasebook = "full_casebook";
        public const string Streak7 = "streak_7";
        public const string AllInkwells = "all_inkwells";
        public const string Questions100 = "questions_100";

        public const int StreakTarget = 7;
        public const int FreeQuestionTarget = 100;

        /// <summary>Display order; names/descriptions are "ui.ach.&lt;id&gt;" / "ui.ach.&lt;id&gt;.desc".</summary>
        public static readonly IReadOnlyList<string> All = new[] { FirstCase, NoHintSolve, UnderPar, FullCasebook, Streak7, AllInkwells, Questions100 };

        /// <summary>"Full Casebook" for one case: every variant of it solved. Id: full_casebook_&lt;caseId&gt;.</summary>
        public static string FullCasebookFor(string caseId) => FullCasebook + "_" + caseId;

        /// <summary>Every achievement id for the shipped story cases (global list + one Full Casebook per case).</summary>
        public static IReadOnlyList<string> AllFor(ContentFacts content) =>
            All.Concat(content.VariantsByCase.Keys.OrderBy(k => k, System.StringComparer.Ordinal).Select(FullCasebookFor)).ToArray();

        /// <summary>Store ids: Steam API name, Game Center id, Play Games resource name (docs/ACHIEVEMENTS.md).</summary>
        public static (string steam, string gameCenter, string playGames) PlatformIds(string id) =>
            ("ACH_" + id.ToUpperInvariant(), "fogbound.ach." + id, "achievement_" + id);

        /// <summary>Ids newly earned by <paramref name="save"/> (not yet in <see cref="SaveData.Achievements"/>).</summary>
        public static IReadOnlyList<string> Earned(SaveData save, ContentFacts content, string todayKey)
        {
            var have = save.Achievements;
            var earned = new List<string>();
            void Check(string id, bool met)
            {
                if (met && !have.Contains(id)) earned.Add(id);
            }

            var solved = save.Cases.Where(kv => kv.Value.Solved).ToArray();
            Check(FirstCase, save.Cases.Any(kv => kv.Value.VariantsSolved.Count > 0));
            Check(NoHintSolve, solved.Any(kv => kv.Value.Hints == 0));
            Check(UnderPar, solved.Any(kv => content.ParByCase.TryGetValue(kv.Key, out var par) && kv.Value.Questions < par));
            Check(FullCasebook, save.Cases.Any(kv =>
                content.VariantsByCase.TryGetValue(kv.Key, out var n) && n > 0 && kv.Value.VariantsSolved.Distinct().Count() >= n));
            foreach (var kv in content.VariantsByCase)
                Check(FullCasebookFor(kv.Key), kv.Value > 0 && save.Cases.TryGetValue(kv.Key, out var cp) && cp.VariantsSolved.Distinct().Count() >= kv.Value);
            Check(Streak7, DailyStats.Summarise(save.Daily, todayKey).MaxStreak >= StreakTarget);
            Check(AllInkwells, content.InkwellTotal > 0 && save.InkwellsFound.Distinct().Count() >= content.InkwellTotal);
            Check(Questions100, save.FreeQuestions >= FreeQuestionTarget);
            return earned;
        }

        public static SaveData Grant(SaveData save, IEnumerable<string> ids) =>
            save with { Achievements = save.Achievements.Concat(ids.Where(i => !save.Achievements.Contains(i))).ToArray() };
    }
}
