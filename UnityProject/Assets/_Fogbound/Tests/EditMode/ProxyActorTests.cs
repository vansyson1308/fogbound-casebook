using System.Linq;
using System.Threading;
using Fogbound.Core;
using Fogbound.Services;
using NUnit.Framework;

namespace Fogbound.Tests.EditMode
{
    public class ProxyActorTests
    {
        [Test]
        public void Should_ReadModelReply_When_ProxyAnswers()
        {
            var r = ProxyAiActor.Parse("{\"reply\":\"Home by ten.\",\"facts\":[\"f_crane_alibi\"],\"topicId\":\"t_crane_alibi\",\"mood\":\"nervous\",\"intent\":\"question\",\"source\":\"model\"}");
            Assert.AreEqual("Home by ten.", r.Reply);
            CollectionAssert.AreEqual(new[] { "f_crane_alibi" }, r.Facts.ToArray());
            Assert.AreEqual("t_crane_alibi", r.TopicId);
            Assert.AreEqual(Moods.Nervous, r.Mood);
        }

        [TestCase("{\"reply\":\"I'll not answer.\",\"facts\":[],\"topicId\":\"none\",\"mood\":\"neutral\",\"intent\":\"question\",\"source\":\"fallback\",\"reason\":\"budget\"}", "budget")]
        [TestCase("not json", "bad_json")]
        public void Should_ReportUnavailable_When_ProxyFallsBackOrBreaks(string body, string reason)
        {
            var e = Assert.Throws<ActorUnavailableException>(() => ProxyAiActor.Parse(body));
            Assert.AreEqual(reason, e.Reason);
        }

        [Test]
        public void Should_BeDisabledAndRefuse_When_NoProxyUrl()
        {
            var actor = new ProxyAiActor("", "device");
            Assert.IsFalse(actor.Enabled);
            var e = Assert.Throws<ActorUnavailableException>(() => actor.Ask(new SuspectAsk(), CancellationToken.None).GetAwaiter().GetResult());
            Assert.AreEqual("disabled", e.Reason);
        }
    }
}
