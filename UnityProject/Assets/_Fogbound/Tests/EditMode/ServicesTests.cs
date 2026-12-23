using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Fogbound.Core;
using Fogbound.Services;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fogbound.Tests.EditMode
{
    public class ServicesTests
    {
        private string _dir;

        [SetUp]
        public void SetUp() => _dir = Path.Combine(Path.GetTempPath(), "fogbound_tests_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            ServiceLocator.Uninstall();
        }

        [Test]
        public void Should_PersistAcrossInstances_When_StorageHasDirectory()
        {
            new MockStorage(_dir).Set("k1", "{\"a\":1}").GetAwaiter().GetResult();
            var again = new MockStorage(_dir).Get("k1").GetAwaiter().GetResult();
            Assert.AreEqual("{\"a\":1}", again);
        }

        [Test]
        public void Should_ReturnNull_When_KeyMissing()
        {
            Assert.IsNull(new MockStorage().Get("nope").GetAwaiter().GetResult());
        }

        [TestCase("../escape")]
        [TestCase("a/b")]
        [TestCase("")]
        public void Should_RejectKey_When_KeyIsUnsafe(string key)
        {
            Assert.Throws<ArgumentException>(() => new MockStorage(_dir).Set(key, "{}").GetAwaiter().GetResult());
        }

        [Test]
        public void Should_WriteNothingMore_When_StoreIsClosedForDeletion()
        {
            var storage = new MockStorage(_dir);
            var store = new SaveStore(storage);
            store.Save(SaveData.New() with { Xp = 77 }).GetAwaiter().GetResult();
            store.Close().GetAwaiter().GetResult();
            storage.DeleteAll().GetAwaiter().GetResult();
            Assert.AreEqual(0, store.Current.Xp);
            Assert.Throws<InvalidOperationException>(() => store.Update(d => d with { Xp = 1 }).GetAwaiter().GetResult());
            Assert.IsNull(storage.Get(SaveData.StorageKey).GetAwaiter().GetResult(), "nothing comes back after the deletion");
        }

        [Test]
        public void Should_RoundTripSave_When_StoreSavesAndLoads()
        {
            var storage = new MockStorage(_dir);
            var data = SaveData.New() with { Xp = 77, Settings = new SettingsData { Lang = "vi", TextSize = "L" } };
            new SaveStore(storage).Save(data).GetAwaiter().GetResult();

            var reloaded = new SaveStore(new MockStorage(_dir));
            var back = reloaded.Load().GetAwaiter().GetResult();
            Assert.IsFalse(reloaded.IsFresh);
            Assert.AreEqual(SaveCodec.ToJson(data), SaveCodec.ToJson(back));
        }

        [Test]
        public void Should_BackUpAndReset_When_SaveIsCorrupt()
        {
            var storage = new MockStorage(_dir);
            storage.Set(SaveData.StorageKey, "{ broken").GetAwaiter().GetResult();
            var store = new SaveStore(storage);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("unreadable save"));
            var loaded = store.Load().GetAwaiter().GetResult();
            Assert.IsTrue(store.IsFresh);
            Assert.AreEqual(0, loaded.Xp);
            Assert.AreEqual("{ broken", storage.Get(SaveStore.CorruptBackupKey).GetAwaiter().GetResult());
        }

        [Test]
        public void Should_AnswerFromTopic_When_LineMatchesAlias()
        {
            var c = LoadClockmaker();
            var ai = new MockAiActor(id => id == c.Id ? c : null);
            var topic = c.Topic("t_lottie_alibi");
            var reply = ai.Ask(new SuspectAsk
            {
                CaseId = c.Id, Variant = "A", SuspectId = "lottie", Line = "So — where were you, Miss Harrow?",
                Topics = new[] { new TopicRef(topic.Id, topic.Label) },
                Revealable = new[] { new FactRef("f_lottie_alibi", ""), new FactRef("f_lottie_heard_man", "") },
            }, CancellationToken.None).GetAwaiter().GetResult();

            Assert.AreEqual("t_lottie_alibi", reply.TopicId);
            CollectionAssert.AreEquivalent(new[] { "f_lottie_alibi", "f_lottie_heard_man" }, reply.Facts.ToArray());
            StringAssert.Contains("Birkbeck", reply.Reply);
        }

        [Test]
        public void Should_NeverRevealUnofferedFacts_When_Answering()
        {
            var c = LoadClockmaker();
            var ai = new MockAiActor(_ => c);
            var topic = c.Topic("t_lottie_alibi");
            var reply = ai.Ask(new SuspectAsk
            {
                CaseId = c.Id, Variant = "A", SuspectId = "lottie", Line = "where were you",
                Topics = new[] { new TopicRef(topic.Id, topic.Label) },
                Revealable = new[] { new FactRef("f_lottie_alibi", "") },
            }, CancellationToken.None).GetAwaiter().GetResult();
            CollectionAssert.AreEqual(new[] { "f_lottie_alibi" }, reply.Facts.ToArray());
        }

        [Test]
        public void Should_UseFallbackLine_When_NoAliasMatches()
        {
            var c = LoadClockmaker();
            var ai = new MockAiActor(_ => c);
            var reply = ai.Ask(new SuspectAsk { CaseId = c.Id, Variant = "A", SuspectId = "lottie", Line = "Do you like turnips?" },
                CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(SuspectReply.NoTopic, reply.TopicId);
            Assert.IsEmpty(reply.Facts);
            CollectionAssert.Contains(c.Suspect("lottie").FallbackLines.ToArray(), reply.Reply);
        }

        [Test]
        public void Should_KeepLastEvents_When_RingBufferOverflows()
        {
            var analytics = new MockAnalytics(logToConsole: false);
            for (var i = 0; i < MockAnalytics.Capacity + 10; i++) analytics.Event("e" + i);
            Assert.AreEqual(MockAnalytics.Capacity, analytics.Recent.Count);
            Assert.AreEqual("e10", analytics.Recent[0].Name);
            analytics.Milestone("tutorial_complete");
            Assert.IsTrue(analytics.Recent.Last().IsMilestone);
        }

        [Test]
        public void Should_ParseTypedValues_When_ReadingRemoteConfig()
        {
            var config = new MockRemoteConfig(new[]
            {
                new DevConfig.Entry { key = "cap", value = "30" },
                new DevConfig.Entry { key = "on", value = "true" },
                new DevConfig.Entry { key = "list", value = "[\"a\",\"b\"]" },
                new DevConfig.Entry { key = "bad", value = "x" },
            });
            Assert.AreEqual(30, config.Get("cap", 0));
            Assert.IsTrue(config.Get("on", false));
            CollectionAssert.AreEqual(new[] { "a", "b" }, config.Get<List<string>>("list", null));
            Assert.AreEqual(5, config.Get("missing", 5));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("not a Int32"));
            Assert.AreEqual(7, config.Get("bad", 7));
        }

        [Test]
        public void Should_WriteTheRightBeforeSuccess_When_BuyingNonConsumable()
        {
            var save = new SaveStore(new MockStorage(_dir));
            save.Load().GetAwaiter().GetResult();
            var shop = new MockPurchases();
            shop.Attach(new SaveJournal(() => save.Current, save.Update));
            Assert.IsTrue(shop.Buy("pack1_lamplighter", CancellationToken.None).GetAwaiter().GetResult().Success);
            Assert.IsFalse(shop.Buy("nope", CancellationToken.None).GetAwaiter().GetResult().Success);

            var reloaded = new SaveStore(new MockStorage(_dir)).Load().GetAwaiter().GetResult();
            Assert.IsTrue(Entitlements.Owns(reloaded, "pack1_lamplighter"), "on disk when Buy returns");
        }

        [TestCase(BuildChannel.Release)]
        [TestCase(BuildChannel.Internal)]
        public void Should_HaveNoTill_When_BuildNamesNoCommerceServer(BuildChannel channel)
        {
            var locator = ScriptableObject.CreateInstance<ServiceLocator>();
            try
            {
                var set = locator.Build(new BuildProfile(channel), _ => null);
                Assert.IsNotInstanceOf<MockPurchases>(set.Purchases, "a player build never pretends to sell");
                Assert.IsFalse(set.Purchases.Configured);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(locator);
            }
        }

        [Test]
        public void Should_RankByScore_When_ReadingLeaderboard()
        {
            var board = new MockLeaderboard("Me");
            board.Submit("daily", 50, new LeaderboardMeta(false, 9)).GetAwaiter().GetResult();
            board.Submit("daily", 90, new LeaderboardMeta(true, 7)).GetAwaiter().GetResult();
            var top = board.Top("daily", 5).GetAwaiter().GetResult();
            Assert.AreEqual(90, top[0].Score);
            Assert.AreEqual(1, top[0].Rank);
            Assert.IsTrue(top[0].Assisted);
        }

        [Test]
        public void Should_HideMic_When_SpeechUnavailable()
        {
            var speech = new MockSpeech();
            Assert.IsFalse(speech.Available);
            Assert.Throws<InvalidOperationException>(() => speech.Start("en", _ => { }, _ => { }, _ => { }));
        }

        [Test]
        public void Should_Throw_When_ServicesNotInstalled()
        {
            ServiceLocator.Uninstall();
            Assert.IsFalse(ServiceLocator.IsReady);
            Assert.Throws<InvalidOperationException>(() => _ = ServiceLocator.Current);
        }

        [Test]
        public void Should_BuildMockSet_When_InEditor()
        {
            var locator = ScriptableObject.CreateInstance<ServiceLocator>();
            try
            {
                Assert.AreEqual(ServicesProfile.Mock, locator.ResolveProfile());
                var set = locator.Build(new BuildProfile(BuildChannel.Dev), _ => null);
                Assert.IsInstanceOf<LocalStorage>(set.Storage);
                Assert.IsFalse(string.IsNullOrEmpty(set.Player.Id));
                ServiceLocator.Install(set);
                Assert.AreSame(set, ServiceLocator.Current);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(locator);
            }
        }

        private static CaseData LoadClockmaker()
        {
            var path = Path.Combine(Application.dataPath, "StreamingAssets", "cases", "c01_clockmaker.json");
            return CaseLoader.FromJson(File.ReadAllText(path));
        }
    }
}
