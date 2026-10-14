#nullable enable
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class ReplyCacheTests
    {
        private static SuspectAsk Ask(string line, params string[] facts) => new SuspectAsk
        {
            CaseId = "c01", Variant = "A", SuspectId = "crane", Lang = "en", Line = line,
            Revealable = System.Array.ConvertAll(facts, f => new FactRef(f, "")),
        };

        [Test]
        public void Should_HitIgnoringCaseAndPunctuation_When_SameState()
        {
            var cache = new ReplyCache();
            cache.Put(Ask("Where were you after ten?", "f_a", "f_b"), new SuspectReply { Reply = "Home." });
            Assert.IsTrue(cache.TryGet(Ask("where were you AFTER ten", "f_b", "f_a"), out var r));
            Assert.AreEqual("Home.", r.Reply);
        }

        [Test]
        public void Should_Miss_When_RevealableSetDiffers()
        {
            var cache = new ReplyCache();
            cache.Put(Ask("Where were you?", "f_a"), new SuspectReply { Reply = "Home." });
            Assert.IsFalse(cache.TryGet(Ask("Where were you?", "f_a", "f_b"), out _), "new facts unlocked → ask the actor again");
            Assert.IsFalse(cache.TryGet(Ask("Where were you?", "f_a") with { Variant = "B" }, out _));
            Assert.IsFalse(cache.TryGet(Ask("Where were you?", "f_a") with { Lang = "vi" }, out _));
        }

        [Test]
        public void Should_EvictLeastRecentlyUsed_When_Full()
        {
            var cache = new ReplyCache(2);
            cache.Put(Ask("one"), new SuspectReply { Reply = "1" });
            cache.Put(Ask("two"), new SuspectReply { Reply = "2" });
            Assert.IsTrue(cache.TryGet(Ask("one"), out _));
            cache.Put(Ask("three"), new SuspectReply { Reply = "3" });
            Assert.IsTrue(cache.TryGet(Ask("one"), out _));
            Assert.IsFalse(cache.TryGet(Ask("two"), out _));
            Assert.AreEqual(2, cache.Count);
        }

        [Test]
        public void Should_CarryPersonaButNoTruth_When_BuildingActorRequest()
        {
            var c = TestContent.LoadCase("c01_clockmaker");
            var s = CaseSession.Start(c, "A");
            var ask = s.AskFree("crane", "Do you like turnips?", "en").Ask!;
            Assert.AreEqual("crane", ask.SuspectId);
            Assert.IsNotEmpty(ask.Name);
            Assert.IsNotEmpty(ask.Personality);
            Assert.IsNotEmpty(ask.FallbackLines);
            Assert.AreEqual(c.Public.Summary, ask.CaseSummaryPublic);
            StringAssert.DoesNotContain("In truth", ask.CoverStory);
            Assert.IsNotNull(ask.Tells, "A's culprit has authored tells");
            var innocent = CaseSession.Start(c, "A").AskFree("pymm", "Do you like turnips?", "en").Ask!;
            Assert.IsNull(innocent.Tells, "tells only for the culprit's variant as authored");
        }
    }
}
