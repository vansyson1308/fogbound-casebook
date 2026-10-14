#nullable enable
using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class MetaTests
    {
        private static readonly ContentFacts Content = new ContentFacts(
            new Dictionary<string, int> { ["c01"] = 22 }, new Dictionary<string, int> { ["c01"] = 3 }, 2);

        [TestCase(0, Ranks.Constable)]
        [TestCase(249, Ranks.Constable)]
        [TestCase(250, Ranks.Sergeant)]
        [TestCase(1500, Progression.ChiefInspector)]
        [TestCase(99999, Ranks.Master)]
        public void Should_GiveTitle_When_XpReachesThreshold(int xp, string title)
        {
            Assert.AreEqual(title, Progression.TitleFor(xp).Id);
        }

        [Test]
        public void Should_PayOncePerVariant_When_CaseSolvedAgain()
        {
            var s = Progression.RewardCase(SaveData.New(), "c01", "A", 86, solved: true);
            Assert.AreEqual((86, 8), (s.Xp, s.Shillings));
            s = Progression.RewardCase(s, "c01", "A", 100, solved: true);
            Assert.AreEqual((86, 8), (s.Xp, s.Shillings), "replay pays nothing");
            s = Progression.RewardCase(s, "c01", "B", 70, solved: true);
            Assert.AreEqual((156, 15), (s.Xp, s.Shillings));
            Assert.AreEqual(s, Progression.RewardCase(s, "c01", "C", 90, solved: false));
        }

        [Test]
        public void Should_PayFiveShillings_When_DailySolvedOnce()
        {
            var s = Progression.RewardDaily(SaveData.New(), "2026-11-02", new DailyResult { Solved = true, Score = 80, Q = 9 });
            Assert.AreEqual(Progression.DailyShillings, s.Shillings);
            Assert.AreEqual(Progression.DailyXpBase + 40, s.Xp);
            Assert.AreEqual(s, Progression.RewardDaily(s, "2026-11-02", new DailyResult { Solved = true, Score = 100 }));
        }

        [Test]
        public void Should_EarnAchievementsOnce_When_ConditionsMet()
        {
            var s = SaveData.New() with
            {
                Cases = new Dictionary<string, CaseProgress>
                {
                    ["c01"] = new CaseProgress { Solved = true, Hints = 0, Questions = 18, VariantsSolved = new[] { "A", "B", "C" } },
                },
                InkwellsFound = new[] { "c01:a", "c01:b" },
                FreeQuestions = 100,
            };
            var earned = Achievements.Earned(s, Content, "2026-11-10");
            CollectionAssert.AreEquivalent(new[]
            {
                Achievements.FirstCase, Achievements.NoHintSolve, Achievements.UnderPar, Achievements.FullCasebook,
                Achievements.FullCasebookFor("c01"), Achievements.AllInkwells, Achievements.Questions100,
            }, earned);
            var granted = Achievements.Grant(s, earned);
            Assert.IsEmpty(Achievements.Earned(granted, Content, "2026-11-10"));
        }

        [Test]
        public void Should_EarnStreak7_When_SevenUtcDaysSolved()
        {
            var daily = new DailyProgress();
            for (var d = 1; d <= 7; d++) daily = DailyStats.Record(daily, $"2026-11-0{d}", new DailyResult { Solved = true, Q = 9 });
            var earned = Achievements.Earned(SaveData.New() with { Daily = daily }, Content, "2026-11-07");
            CollectionAssert.Contains(earned, Achievements.Streak7);
        }

        [Test]
        public void Should_BuyThenPlaceAndMoveInkwell_When_EnoughShillings()
        {
            var s = SaveData.New() with { Shillings = 40 };
            Assert.AreEqual(StudyError.NotOwned, Study.Place(s, "rug_persian").Error);
            Assert.AreEqual(StudyError.NotEnoughShillings, Study.Buy(s, "desk_bureau").Error);
            var bought = Study.Buy(s, "rug_persian");
            Assert.IsTrue(bought.Ok);
            Assert.AreEqual(5, bought.Save.Shillings);
            Assert.AreEqual(StudyError.AlreadyOwned, Study.Buy(bought.Save, "rug_persian").Error);
            var placed = Study.Place(bought.Save, "rug_persian");
            Assert.AreEqual("rug_persian", Study.Placed(placed.Save, "rug").Id);
            Assert.AreEqual("rug", Study.InkwellSlot(placed.Save));
            Assert.AreEqual("desk", Study.InkwellSlot(SaveData.New()));
            Assert.AreEqual("desk_plain", Study.Placed(SaveData.New(), "desk").Id, "free starter shows by default");
        }

        [Test]
        public void Should_HaveFreeStarterInEverySlot_When_CatalogDefined()
        {
            foreach (var slot in Study.Slots)
                Assert.AreEqual(1, Study.ForSlot(slot).Count(i => i.Price == 0 && !i.Premium), slot + ": one free starter");
            Assert.AreEqual(Study.Catalog.Count, Study.Catalog.Select(i => i.Id).Distinct().Count());
        }

        [Test]
        public void Should_RoundTripNewSaveFields_When_Serialised()
        {
            var s = SaveData.New() with
            {
                DecorOwned = new[] { "rug_tartan" },
                LastPlacedSlot = "rug",
                FreeQuestions = 3,
                Achievements = new[] { Achievements.FirstCase },
                Rewarded = new[] { "c01:A" },
                Notify = new NotifyPrefs { Asked = true, Enabled = true, Hour = 7 },
                Daily = DailyStats.Record(new DailyProgress(), "2026-11-02", new DailyResult { Solved = true, Hints = 1, MiniId = "m01", Variant = "B" }),
            };
            var back = SaveCodec.FromJson(SaveCodec.ToJson(s));
            Assert.AreEqual("rug", back.LastPlacedSlot);
            Assert.AreEqual(7, back.Notify.Hour);
            Assert.IsTrue(back.Daily.History["2026-11-02"].Assisted);
            CollectionAssert.AreEqual(s.Rewarded, back.Rewarded);
            StringAssert.DoesNotContain("assisted", SaveCodec.ToJson(s));
        }
    }
}
