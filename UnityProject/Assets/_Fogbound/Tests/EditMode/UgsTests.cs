using System.Linq;
using Fogbound.Core;
using Fogbound.Services;
using NUnit.Framework;

namespace Fogbound.Tests.EditMode
{
    public class UgsTests
    {
        [Test]
        public void Should_MapEveryDailyBucketToTheResettingBoard_When_Submitting()
        {
            Assert.AreEqual(UgsLeaderboard.DailyBoard, UgsLeaderboard.BoardFor(DailyScheduler.LeaderboardId("2026-11-14")));
            Assert.AreEqual("all_time_xp", UgsLeaderboard.BoardFor("all_time_xp"));
        }

        [Test]
        public void Should_KeepLocalBehaviour_When_UgsNotInitialised()
        {
            Assert.IsFalse(Ugs.Ready);
            var board = new UgsLeaderboard(new MockLeaderboard("T"));
            Assert.Throws<System.InvalidOperationException>(() => board.Submit("me_20261114", 1, new LeaderboardMeta(false, 9)).GetAwaiter().GetResult(),
                "offline submit is reported (the daily keeps its local result)");
            Assert.AreEqual(1, board.Top("me_20261114", 5).GetAwaiter().GetResult().Count, "offline top shows the local entry");

            var config = new UgsRemoteConfig(new MockRemoteConfig(new[] { new DevConfig.Entry { key = RemoteKeys.HintPrice, value = "3" } }));
            Assert.AreEqual(3, config.Get(RemoteKeys.HintPrice, RemoteKeys.HintPriceDefault), "falls back to in-build defaults");
            Assert.AreEqual(RemoteKeys.AiEnabledDefault, config.Get(RemoteKeys.AiEnabled, RemoteKeys.AiEnabledDefault));
        }

        [Test]
        public void Should_GiveStableDistinctIds_When_SchedulingReminders()
        {
            var ids = Reminders.Ids.Select(LocalNotify.NumericId).ToArray();
            CollectionAssert.AllItemsAreUnique(ids);
            Assert.AreEqual(ids[0], LocalNotify.NumericId(Reminders.Ids[0]));
        }

        [Test]
        public void Should_ForgetEverything_When_StorageDeleted()
        {
            var dir = System.IO.Path.Combine(UnityEngine.Application.temporaryCachePath, "del_" + System.Guid.NewGuid().ToString("N"));
            var storage = new MockStorage(dir);
            storage.Set("fogbound_save_v1", "{}").GetAwaiter().GetResult();
            storage.DeleteAll().GetAwaiter().GetResult();
            Assert.IsNull(storage.Get("fogbound_save_v1").GetAwaiter().GetResult());
            Assert.IsNull(new MockStorage(dir).Get("fogbound_save_v1").GetAwaiter().GetResult(), "gone from disk too");
            System.IO.Directory.Delete(dir, true);
        }

        [Test]
        public void Should_StoreAnalyticsChoice_When_ToggledInSettings()
        {
            var off = SettingsRules.Apply(new SettingsData(), SettingsRules.Analytics, SettingsRules.Off);
            Assert.IsFalse(off.Analytics);
            Assert.AreEqual(SettingsRules.Off, SettingsRules.Selected(off, SettingsRules.Analytics));
            Assert.IsFalse(new SettingsData().AnalyticsAllowed, "off until the player says yes");
        }
    }
}
