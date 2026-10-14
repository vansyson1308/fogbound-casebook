using Fogbound.Core;
using Fogbound.Services;
using NUnit.Framework;

namespace Fogbound.Tests.EditMode
{
    public class PlatformAchievementsTests
    {
        [Test]
        public void Should_KeepMock_When_NotOnDevice()
        {
            Assert.IsNull(MobileAchievements.ForCurrentPlatform(), "Editor keeps the mock; Game Center / Play Games are device-only");
        }

        [Test]
        public void Should_NotThrow_When_UnlockingOffDevice()
        {
            Assert.DoesNotThrow(() => new GameCenterAchievements().Unlock("first_case"));
            Assert.DoesNotThrow(() => new PlayGamesAchievements().Unlock("first_case"));
        }

        [Test]
        public void Should_MapStoreIds_When_PlatformIdsAsked()
        {
            var (steam, gameCenter, playGames) = Achievements.PlatformIds("first_case");
            Assert.AreEqual("ACH_FIRST_CASE", steam);
            Assert.AreEqual("fogbound.ach.first_case", gameCenter);
            Assert.AreEqual("achievement_first_case", playGames, "resource name in games-ids.xml");
        }
    }
}
