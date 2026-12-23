using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fogbound.Core;
using Fogbound.Runtime;
using Fogbound.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>
    /// M5: achievements unlock through the platform hook in the Editor (mock), and the seasonal case stays closed
    /// in this release, whatever Remote Config says.
    /// </summary>
    public class M5FlowTests
    {
        private const float Timeout = 30f;

        private string _dir;
        private MockPlatformAchievements _achievements;
        private Bootstrapper _boot;

        private IEnumerator Boot(params DevConfig.Entry[] config)
        {
            _dir = Path.Combine(Application.temporaryCachePath, "m5_" + Guid.NewGuid().ToString("N"));
            _achievements = new MockPlatformAchievements();
            ServiceLocator.Install(new ServiceSet(new MockStorage(_dir), new MockAiActor(_ => null), new MockSpeech(), new MockPurchases(),
                new MockLeaderboard("T"), new MockShare(), new MockAnalytics(false), new MockNotify(), new MockRemoteConfig(config),
                new MockPlayer("m5-player", "T", "en")) { Achievements = _achievements });
            yield return SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            yield return Until(() => _boot.IsBooted);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _boot?.Context?.CloseCase();
            ServiceLocator.Uninstall();
            yield return null;
            if (_dir != null && Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Should_UnlockPlatformAchievement_When_FirstCaseSolved()
        {
            yield return Boot();
            var c = default(CaseController);
            yield return Open("c01_clockmaker", x => c = x);
            yield return SolveWithChips(c);
            yield return Until(() => _achievements.Unlocked.Contains(Achievements.FirstCase));
            CollectionAssert.Contains(_boot.Context.Save.Current.Achievements.ToArray(), Achievements.FirstCase);
        }

        [UnityTest]
        public IEnumerator Should_KeepSeasonalCaseClosed_When_ItIsNotPartOfThisRelease()
        {
            // Even a remote flag cannot open a product the binary does not sell.
            yield return Boot(new DevConfig.Entry { key = RemoteKeys.SeasonalSale, value = StoreCatalog.Xmas });
            var ctx = _boot.Context;
            Assert.IsFalse(ctx.Shop.Offers(StoreCatalog.Xmas));
            var buy = ctx.Shop.Buy("seasonal_xmas", default);
            yield return Until(() => buy.IsCompleted);
            Assert.AreEqual(BuyStatus.Unavailable, buy.Result.Status);
            Assert.IsEmpty(ctx.Save.Current.OwnedPacks);
        }

        private IEnumerator Open(string caseId, Action<CaseController> done)
        {
            CaseController opened = null;
            async Awaitable OpenIt() => opened = await _boot.Context.OpenCase(caseId, default);
            _ = OpenIt();
            yield return Until(() => opened != null);
            done(opened);
        }

        private static IEnumerator SolveWithChips(CaseController c)
        {
            var v = c.Session.Variant;
            foreach (var a in SolutionPlanner.Plan(c.Data, v.Id, v.Proof))
            {
                if (a.Produces.Length > 0 && c.State.Knows(a.Produces)) continue;
                switch (a.Kind)
                {
                    case PlanActionKind.Collect: c.Collect(a.Target); break;
                    case PlanActionKind.Ask:
                        for (var i = 0; i < 2 && !c.State.Knows(a.Produces); i++)
                        {
                            if (c.State.PatienceOf(a.Suspect) <= 1 && !c.State.TeaUsed) c.UseTea(a.Suspect);
                            c.AskTopic(a.Suspect, a.Target);
                        }
                        break;
                    case PlanActionKind.Present: c.Present(a.Suspect, a.Target); break;
                    case PlanActionKind.Link: c.Link(a.Target, a.Second); break;
                }
            }
            Assert.IsTrue(c.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]).Correct, $"{c.Data.Id}/{v.Id}");
            yield return null;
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
