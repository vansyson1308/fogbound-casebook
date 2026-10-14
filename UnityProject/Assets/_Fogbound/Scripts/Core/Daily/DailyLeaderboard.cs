#nullable enable
using System;

namespace Fogbound.Core
{
    /// <summary>
    /// Morning Edition ranking (GDD §11.2): score desc → questions asc → time asc, packed into one integer because the
    /// leaderboard service sorts by a single score. Layout: score × 10⁶ + (999 − questions) × 10³ + (999 − seconds).
    /// </summary>
    public static class DailyLeaderboard
    {
        public const int Cap = 999;

        public static int Pack(int score, int questions, int seconds)
        {
            var s = Math.Max(0, Math.Min(100, score));
            var q = Math.Max(0, Math.Min(Cap, questions));
            var t = Math.Max(0, Math.Min(Cap, seconds));
            return s * 1_000_000 + (Cap - q) * 1_000 + (Cap - t);
        }

        public static (int score, int questions, int seconds) Unpack(int packed) =>
            (packed / 1_000_000, Cap - packed / 1_000 % 1_000, Cap - packed % 1_000);
    }
}
