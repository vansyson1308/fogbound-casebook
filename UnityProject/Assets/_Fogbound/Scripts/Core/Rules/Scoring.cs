#nullable enable
using System;

namespace Fogbound.Core
{
    public static class Ranks
    {
        public const string Master = "master";
        public const string Inspector = "inspector";
        public const string Sergeant = "sergeant";
        public const string Constable = "constable";
    }

    public sealed record ScoreBreakdown(
        int Culprit, int Motive, int Method, int Proof,
        int OverParPenalty, int HintPenalty, int RescuePenalty, int AttemptPenalty,
        int Total, bool Capped)
    {
        public string Rank => Scoring.Rank(Total);
    }

    /// <summary>GDD §5.5 scoring with Design Bible §2.1 attempt penalty.</summary>
    public static class Scoring
    {
        public const int CulpritPoints = 50;
        public const int MotivePoints = 15;
        public const int MethodPoints = 15;
        public const int ProofPoints = 10;
        public const int PerQuestionOverPar = 2;
        public const int PerHint = 5;
        public const int PerRescue = 10;
        public const int PerFailedAttempt = 15;
        public const int UnsolvedCap = 20;

        /// <param name="validProofs">How many of the two proof cards are in the variant's proof list (0–2).</param>
        /// <param name="failedAttempts">Wrong bundles before this one.</param>
        /// <param name="unsolved">True when the case ends without a correct bundle; the total is capped.</param>
        public static ScoreBreakdown Score(bool culprit, bool motive, bool method, int validProofs,
            int questions, int par, int hints, int rescues, int failedAttempts, bool unsolved)
        {
            var c = culprit ? CulpritPoints : 0;
            var mo = motive ? MotivePoints : 0;
            var me = method ? MethodPoints : 0;
            var p = Math.Max(0, Math.Min(2, validProofs)) * ProofPoints;
            var overPar = Math.Max(0, questions - par) * PerQuestionOverPar;
            var hintP = hints * PerHint;
            var rescueP = rescues * PerRescue;
            var attemptP = failedAttempts * PerFailedAttempt;
            var total = Math.Max(0, Math.Min(100, c + mo + me + p - overPar - hintP - rescueP - attemptP));
            var capped = unsolved && total > UnsolvedCap;
            if (unsolved) total = Math.Min(total, UnsolvedCap);
            return new ScoreBreakdown(c, mo, me, p, overPar, hintP, rescueP, attemptP, total, capped);
        }

        /// <summary>95+ Master Sleuth · 80+ Inspector · 60+ Sergeant · else Constable.</summary>
        public static string Rank(int score) =>
            score >= 95 ? Ranks.Master : score >= 80 ? Ranks.Inspector : score >= 60 ? Ranks.Sergeant : Ranks.Constable;
    }
}
