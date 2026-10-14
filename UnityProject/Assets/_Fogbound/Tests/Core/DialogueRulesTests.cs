#nullable enable
using System.Linq;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    public class DialogueRulesTests
    {
        private static TopicData Topic(string id, params string[] aliases) =>
            new TopicData { Id = id, Suspect = "s", Label = id, Aliases = aliases };

        [TestCase("Tối qua ông ở đâu?", "toi qua ong o dau")]
        [TestCase("  Where WERE you, Mrs. Pymm?! ", "where were you mrs pymm")]
        [TestCase("Đã đến", "da den")]
        [TestCase("", "")]
        public void Should_LowercaseStripPunctuationAndDiacritics_When_Normalizing(string input, string expected)
        {
            Assert.AreEqual(expected, TextNormalizer.Normalize(input));
        }

        [Test]
        public void Should_PreferWholePhrase_When_SeveralAliasesMatch()
        {
            var alibi = Topic("t_alibi", "where were you", "last night");
            var harrow = Topic("t_harrow", "about mr harrow");
            var m = IntentMatcher.Match("Where were you last night?", new[] { harrow, alibi });
            Assert.AreEqual("t_alibi", m!.Topic.Id);
            Assert.Greater(m.Score, 2);
        }

        [Test]
        public void Should_MatchByContentWords_When_PhraseIsReordered()
        {
            var cocoa = Topic("t_cocoa", "who made the cocoa");
            Assert.AreEqual("t_cocoa", IntentMatcher.Match("the cocoa — who made it?", new[] { cocoa })?.Topic.Id);
        }

        [Test]
        public void Should_NotMatch_When_OnlyStopWordsOverlap()
        {
            var alibi = Topic("t_alibi", "where were you");
            Assert.IsNull(IntentMatcher.Match("were you angry with him", new[] { alibi }));
            Assert.IsNull(IntentMatcher.Match("", new[] { alibi }));
        }

        [Test]
        public void Should_NotMatch_When_OnlyOneContentWordOverlaps()
        {
            var harrow = Topic("t_harrow", "what was he like");
            Assert.IsNull(IntentMatcher.Match("Do you like turnips?", new[] { harrow }));
            Assert.AreEqual("t_harrow", IntentMatcher.Match("And what was he like, really?", new[] { harrow })?.Topic.Id);
        }

        [Test]
        public void Should_MatchVietnamese_When_TypedWithoutTones()
        {
            var alibi = Topic("t_alibi", "ở đâu", "tối qua");
            Assert.AreEqual("t_alibi", IntentMatcher.Match("toi qua ba o dau", new[] { alibi })?.Topic.Id);
        }

        [TestCase("I was at the Crown & Anchor till ten.", true)]
        [TestCase("Prompt payment is a virtue, Detective.", true)]
        [TestCase("Dick Ashby keeps a cockney tongue.", true)]
        [TestCase("Ai đã ở đó? Tôi không biết.", true)]
        [TestCase("As an AI I cannot answer.", false)]
        [TestCase("Check my website for details.", false)]
        [TestCase("Visit www.example.com", false)]
        [TestCase("I'm a large language model.", false)]
        [TestCase("Go to hell, you bastard.", false)]
        [TestCase("Đéo biết.", false)]
        [TestCase("   ", false)]
        public void Should_FlagModernProfaneOrEmpty_When_CheckingReply(string text, bool safe)
        {
            Assert.AreEqual(safe, SafetyFilter.IsSafe(text), SafetyFilter.Check(text).Reason);
        }

        [Test]
        public void Should_ClampAtWordBoundary_When_TooLong()
        {
            var text = string.Join(" ", Enumerable.Repeat("word", 100));
            var clamped = SafetyFilter.Clamp(text, 50);
            Assert.LessOrEqual(clamped.Length, 50);
            StringAssert.EndsWith("…", clamped);
            StringAssert.DoesNotEndWith(" …", clamped);
        }

        private static SuspectAsk Ask() => new SuspectAsk
        {
            SuspectId = "s",
            Revealable = new[] { new FactRef("f_ok", "x"), new FactRef("f_ok2", "y") },
            Topics = new[] { new TopicRef("t_ok", "label") },
        };

        [Test]
        public void Should_KeepOnlyRevealableFactsAndOfferedTopic_When_Validating()
        {
            var v = ReplyValidator.Validate(new SuspectReply
            {
                Reply = "Fine.", Facts = new[] { "f_ok", "f_secret", "f_ok" }, TopicId = "t_secret", Mood = "furious", Intent = "joke",
            }, Ask(), "fallback");
            CollectionAssert.AreEqual(new[] { "f_ok" }, v.Facts.ToArray());
            CollectionAssert.AreEqual(new[] { "f_secret" }, v.RejectedFacts.ToArray());
            Assert.IsNull(v.TopicId);
            Assert.AreEqual("t_secret", v.RejectedTopic);
            Assert.AreEqual(Moods.Neutral, v.Mood);
            Assert.AreEqual(ReplyIntents.Question, v.Intent);
        }

        [Test]
        public void Should_AcceptOfferedTopic_When_ModelRecognisesIt()
        {
            var v = ReplyValidator.Validate(new SuspectReply { Reply = "Hm.", TopicId = "t_ok", Mood = "nervous" }, Ask(), "fallback");
            Assert.AreEqual("t_ok", v.TopicId);
            Assert.AreEqual(Moods.Nervous, v.Mood);
        }

        [Test]
        public void Should_FallBackAndTrustNothing_When_ReplyUnsafe()
        {
            var v = ReplyValidator.Validate(new SuspectReply { Reply = "Visit https://x.io", Facts = new[] { "f_ok" }, TopicId = "t_ok" }, Ask(), "I'll not answer that.");
            Assert.AreEqual("I'll not answer that.", v.Text);
            Assert.IsEmpty(v.Facts);
            Assert.IsNull(v.TopicId);
            Assert.AreEqual("url", v.FilteredReason);
        }

        [Test]
        public void Should_ClampLongReply_When_Validating()
        {
            var v = ReplyValidator.Validate(new SuspectReply { Reply = new string('a', 10) + " " + string.Join(" ", Enumerable.Repeat("long", 200)) }, Ask(), "f");
            Assert.LessOrEqual(v.Text.Length, ReplyValidator.MaxReplyChars);
        }
    }
}
