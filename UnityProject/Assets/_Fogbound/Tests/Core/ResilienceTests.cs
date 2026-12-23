#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>Saves that survive a kill, and "Delete my data" that finishes or says what is left.</summary>
    public class ResilienceTests
    {
        private string _dir = "";

        [SetUp] public void SetUp() => _dir = Path.Combine(Path.GetTempPath(), "fogbound_" + Guid.NewGuid().ToString("N"));
        [TearDown] public void TearDown() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

        private string F(string suffix = "") => Path.Combine(_dir, "k.json" + suffix);

        [Test]
        public void Should_ReadLastGoodCopy_When_KilledAtAnyPointOfAWrite()
        {
            var s = new FileKeyValueStore(_dir);
            s.Write("k", "{\"v\":1}");
            s.Write("k", "{\"v\":2}");
            Assert.AreEqual("{\"v\":2}", s.Read("k"));

            File.WriteAllText(F(".tmp"), "{\"v\":3");
            Assert.AreEqual("{\"v\":2}", s.Read("k"), "killed while writing the new file");

            File.Delete(F(".bak"));
            File.Move(F(), F(".bak"));
            Assert.AreEqual("{\"v\":2}", s.Read("k"), "new file cut short, old one moved: backup");

            File.WriteAllText(F(".tmp"), "{\"v\":3}");
            Assert.AreEqual("{\"v\":3}", s.Read("k"), "killed between the two renames: the finished new file");

            File.WriteAllText(F(), "\0\0\0");
            s.Write("k", "{\"v\":4}");
            Assert.AreEqual("{\"v\":4}", s.Read("k"));
            Assert.AreEqual("{\"v\":2}", File.ReadAllText(F(".bak")), "a damaged file never replaces a good backup");
        }

        [Test]
        public void Should_DeleteCopiesToo_When_StoreCleared()
        {
            var s = new FileKeyValueStore(_dir);
            s.Write("k", "{}");
            s.Write("k", "{\"a\":1}");
            s.Write("ticket", "{}");
            s.DeleteAll(key => key == "ticket");
            Assert.IsNull(s.Read("k"));
            Assert.AreEqual("{}", s.Read("ticket"));
        }

        [Test]
        public void Should_KeepTryingOnlyWhatFailed_When_DeletionPartlyFails()
        {
            var ran = new List<string>();
            var broken = new HashSet<string> { "cloud" };
            DeletionStep Step(string id) => new DeletionStep(id, _ =>
            {
                ran.Add(id);
                if (broken.Contains(id)) throw new IOException("offline");
                return Task.CompletedTask;
            });
            var steps = new[] { Step("server"), Step("cloud"), Step("account") };
            string? saved = null;
            Task Save(DeletionTicket? t)
            {
                saved = t?.ToJson();
                return Task.CompletedTask;
            }

            var first = DataDeletion.Run(new DeletionTicket { Remaining = steps.Select(s => s.Id).ToArray() }, steps, "account", Save, CancellationToken.None).Result;
            Assert.IsFalse(first.Complete);
            CollectionAssert.AreEqual(new[] { "cloud", "account" }, first.Remaining, "the account is still needed to delete the cloud copy");
            CollectionAssert.AreEqual(new[] { "server", "cloud" }, ran);

            ran.Clear();
            broken.Clear();
            var ticket = DeletionTicket.FromJson(saved, steps.Select(s => s.Id))!;
            var second = DataDeletion.Run(ticket, steps, "account", Save, CancellationToken.None).Result;
            Assert.IsTrue(second.Complete);
            CollectionAssert.AreEqual(new[] { "cloud", "account" }, ran, "finished places are not touched again");
            Assert.IsNull(saved, "no ticket once everything is gone");
        }

        [Test]
        public void Should_AssumeEverythingIsLeft_When_TicketUnreadable()
        {
            Assert.IsNull(DeletionTicket.FromJson(null, new[] { "a" }));
            CollectionAssert.AreEqual(new[] { "a", "b" }, DeletionTicket.FromJson("{broken", new[] { "a", "b" })!.Remaining);
        }

        [Test]
        public void Should_LeaveWordsAndPurchasesOnTheDevice_When_CopyingToTheCloud()
        {
            var save = SaveData.New() with
            {
                Xp = 9, OwnedPacks = new[] { "pack1" }, HintsOwned = 3,
                Entitlements = new Dictionary<string, EntitlementRecord> { ["pack1_lamplighter"] = new EntitlementRecord { EntitlementId = "e" } },
                Cases = new Dictionary<string, CaseProgress>
                {
                    ["c01"] = new CaseProgress
                    {
                        Cards = new[] { "f_x" },
                        Transcript = new[]
                        {
                            new TranscriptEntry { Suspect = "a", Source = TurnSource.Chip, QuestionKey = "topic.t.label", QuestionText = "Where?", AnswerKey = "k", AnswerText = "Here" },
                            new TranscriptEntry { Suspect = "a", Source = TurnSource.IntentMatch, QuestionKey = "topic.t.label", QuestionText = "secret typed", AnswerKey = "k", AnswerText = "Here" },
                            new TranscriptEntry { Suspect = "a", Source = TurnSource.Actor, QuestionText = "secret typed", AnswerText = "model words" },
                        },
                    },
                },
            };
            var json = CloudCopy.Outgoing(SaveData.StorageKey, SaveCodec.ToJson(save))!;
            StringAssert.DoesNotContain("secret typed", json);
            StringAssert.DoesNotContain("model words", json);
            StringAssert.DoesNotContain("pack1", json);
            var back = SaveCodec.FromJson(json);
            Assert.AreEqual((9, 1, 0, "Where?"), (back.Xp, back.Cases["c01"].Cards.Count, back.HintsOwned, back.Cases["c01"].Transcript[0].QuestionText));
            Assert.AreEqual(2, back.Cases["c01"].Transcript.Count, "a matched question keeps its written label; a free reply has nothing left to show");
            Assert.IsNull(back.Cases["c01"].Transcript[1].QuestionText);
        }

        [TestCase(DeletionTicket.StorageKey, "{}")]
        [TestCase("fogbound_save_v1_corrupt", "{ secret")]
        [TestCase(SaveData.StorageKey, "{ broken")]
        public void Should_NotUpload_When_ItIsNotAReadableSave(string key, string json) => Assert.IsNull(CloudCopy.Outgoing(key, json));

        [Test]
        public void Should_CollectNothing_When_PlayerWasNeverAsked()
        {
            Assert.IsFalse(new SettingsData().AnalyticsAllowed);
            Assert.IsFalse(SaveCodec.FromJson("{\"v\":1,\"settings\":{\"analytics\":true}}").Settings.AnalyticsAllowed, "an older save had it on without asking");
            var yes = SettingsRules.Apply(new SettingsData(), SettingsRules.Analytics, SettingsRules.On);
            Assert.IsTrue(yes.AnalyticsAllowed);
            var no = SettingsRules.Apply(yes, SettingsRules.Analytics, SettingsRules.Off);
            Assert.IsTrue(!no.AnalyticsAllowed && no.AnalyticsAsked, "a no is remembered");
        }

        [Test]
        public void Should_LoadOlderSave_When_ItHasNoEntitlements()
        {
            var s = SaveCodec.FromJson("{\"v\":1,\"ownedPacks\":[\"pack1\"],\"xp\":7}");
            Assert.IsEmpty(s.Entitlements);
            Assert.IsTrue(Entitlements.OwnsPack(s, "pack1"));
            var granted = Entitlements.Grant(s, "pack1_lamplighter", new EntitlementRecord { EntitlementId = "e", Store = "apple" });
            Assert.AreEqual("e", SaveCodec.FromJson(SaveCodec.ToJson(granted)).Entitlements["pack1_lamplighter"].EntitlementId);
        }
    }
}
