using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fogbound.Core;
using Fogbound.Runtime;
using Fogbound.Services;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Fogbound.Tests.PlayMode
{
    /// <summary>
    /// M4 on mock services: buy the pack in the shop → it downloads (Addressables) → its case is playable to a correct
    /// verdict; hints stay free while no bundle is sold; cancelled and waiting purchases open nothing; "Delete my data" wipes the save and restarts.
    /// </summary>
    public class M4FlowTests
    {
        private const float Timeout = 30f;
        private const string PackCase = "c04_lamplighter_1";

        private string _dir;
        private MockStorage _storage;
        private MockPurchases _purchases;
        private MockAnalytics _analytics;
        private Bootstrapper _boot;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _dir = Path.Combine(Application.temporaryCachePath, "m4_" + Guid.NewGuid().ToString("N"));
            _storage = new MockStorage(_dir);
            _purchases = new MockPurchases();
            _analytics = new MockAnalytics(false);
            ServiceLocator.Install(new ServiceSet(_storage, new MockAiActor(_ => null), new MockSpeech(), _purchases, new MockLeaderboard("T"),
                new MockShare(), _analytics, new MockNotify(), new MockRemoteConfig(new[] { new DevConfig.Entry { key = RemoteKeys.ShowArtPending, value = "true" } }), new MockPlayer("m4-player", "T", "en")));
            yield return Boot();
        }

        private IEnumerator Boot()
        {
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
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Should_PlayPackCase_When_PackBoughtAndDownloaded()
        {
            var router = _boot.Router;
            var ctx = _boot.Context;
            Click(Menu(TitleScreen.Cases));
            yield return Until(() => router.Top is CaseSelectScreen);
            var door = Find<Button>(router.Top, PackCase);
            Assert.AreEqual(ctx.Loc.Ui("ui.cases.packLocked"), door.transform.Find("Title").GetComponent<TMP_Text>().text);
            Assert.IsNull(ctx.Cases.Find(PackCase), "pack case not on the device before purchase");
            yield return Capture("CaseSelect_pack_locked_portrait_390x844.jpg", 390, 844);

            Click(door);
            yield return Until(() => router.Top is ShopScreen shop && shop.Loaded);
            var shopScreen = router.Top;
            yield return Capture("Shop_portrait_390x844.jpg", 390, 844);
            yield return Capture("Shop_landscape_1920x1080.jpg", 1920, 1080);
            Click(Find<Transform>(shopScreen, "pack1_lamplighter").Find("Buy").GetComponent<Button>());
            yield return Until(() => ctx.Save.Current.OwnedPacks.Contains(StoreCatalog.Pack1) && ctx.Shop.Packs.IsInstalled(StoreCatalog.Pack1));
            Assert.IsTrue(_analytics.Recent.Any(e => e.Name == "purchase" && Equals(e.Props["productId"], "pack1_lamplighter")));
            yield return null;
            Assert.AreEqual(ctx.Loc.Ui("ui.shop.owned"), Find<Transform>(shopScreen, "pack1_lamplighter").Find("Buy").GetComponentInChildren<TMP_Text>().text);

            router.Pop();
            yield return Until(() => router.Top is CaseSelectScreen);
            yield return null;
            Click(Find<Button>(router.Top, PackCase));
            yield return Until(() => router.Top is BriefingScreen);
            var c = ctx.ActiveCase;
            Assert.AreEqual(PackCase, c.Data.Id);

            var v = c.Session.Variant;
            foreach (var a in SolutionPlanner.Plan(c.Data, v.Id, v.Proof))
            {
                if (a.Produces.Length > 0 && c.State.Knows(a.Produces)) continue;
                switch (a.Kind)
                {
                    case PlanActionKind.Collect: c.Collect(a.Target); break;
                    case PlanActionKind.Ask:
                        for (var i = 0; i < 2 && !c.State.Knows(a.Produces); i++) c.AskTopic(a.Suspect, a.Target);
                        break;
                    case PlanActionKind.Present: c.Present(a.Suspect, a.Target); break;
                    case PlanActionKind.Link: c.Link(a.Target, a.Second); break;
                }
            }
            Assert.IsTrue(c.Accuse(v.Culprit, v.Motive, v.Method, v.Proof[0], v.Proof[1]).Correct, "pack case solvable after download");
        }

        [UnityTest]
        public IEnumerator Should_KeepHintsFree_When_NoHintBundleIsSold()
        {
            var ctx = _boot.Context;
            var opened = false;
            async Awaitable OpenIt()
            {
                await ctx.OpenCase("c01_clockmaker", default);
                opened = true;
            }
            _ = OpenIt();
            yield return Until(() => opened);
            for (var i = 0; i < HintPolicy.FreePerCase + 2; i++) Assert.IsTrue(ctx.ActiveCase.Hint(1).Ok, "hint " + i);
        }

        [UnityTest]
        public IEnumerator Should_SayWhatHappened_When_PurchaseIsCancelledOrWaits()
        {
            var ctx = _boot.Context;
            _boot.Router.Push(ctx.Screens.shop);
            yield return Until(() => _boot.Router.Top is ShopScreen { Loaded: true });
            Button Buy() => Find<Transform>(_boot.Router.Top, "pack1_lamplighter").Find("Buy").GetComponent<Button>();

            _purchases.FailNext = "cancelled";
            Click(Buy());
            yield return Until(() => Buy().interactable);
            Assert.IsEmpty(ctx.Save.Current.OwnedPacks);
            Assert.IsTrue(_analytics.Recent.Any(e => e.Name == "purchase_not_completed" && Equals(e.Props["status"], "cancelled")));

            _purchases.DeferNext = true;
            Click(Buy());
            yield return Until(() => _analytics.Recent.Any(e => e.Name == "purchase_not_completed" && Equals(e.Props["status"], "deferred")));
            Assert.IsEmpty(ctx.Save.Current.OwnedPacks, "nothing opens before the money arrives");
            Assert.IsFalse(_analytics.Recent.Any(e => e.Name == "purchase"));
        }

        [UnityTest]
        public IEnumerator Should_BringPackBack_When_DataDeletedAndPurchasesRestored()
        {
            var ctx = _boot.Context;
            var buy = ctx.Shop.Buy("pack1_lamplighter", default);
            yield return Until(() => buy.IsCompleted && ctx.Shop.Packs.IsInstalled(StoreCatalog.Pack1));
            var forget = ctx.Save.Save(SaveData.New());
            yield return Until(() => forget.IsCompleted);
            var restore = ctx.Shop.Restore(default);
            yield return Until(() => restore.IsCompleted);
            Assert.AreEqual(RestoreStatus.Restored, restore.Result.Status);
            CollectionAssert.Contains(ctx.Save.Current.OwnedPacks.ToArray(), StoreCatalog.Pack1);
            Assert.AreEqual(1, _analytics.Recent.Count(e => e.Name == "purchase"), "a restore is not a sale");
        }

        [UnityTest]
        public IEnumerator Should_InviteOnce_When_FreeArcIsComplete()
        {
            var ctx = _boot.Context;
            var closed = ctx.FreeCases.ToDictionary(id => id, _ => new CaseProgress { Variant = "A", VariantsSolved = new[] { "A" } });
            var seed = ctx.Save.Update(d => d with { Cases = closed });
            yield return Until(() => seed.IsCompleted);
            Click(Menu(TitleScreen.Cases));
            yield return Until(() => _boot.Router.Top is CaseSelectScreen { Question: { } });
            StringAssert.Contains(MockPurchases.Prices["pack1_lamplighter"], _boot.Router.Top.Question.Body.text, "the price is in the invitation");
            yield return Capture("Offer_portrait_360x640.jpg", 360, 640);
            Click(_boot.Router.Top.Question.No);
            yield return null;
            _boot.Router.Pop();
            yield return null;
            Click(Menu(TitleScreen.Cases));
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsNull(_boot.Router.Top.Question, "asked once");
            Assert.AreEqual(1, _analytics.Recent.Count(e => e.Name == "offer_view"));
        }

        [UnityTest]
        public IEnumerator Should_WipeSaveAndRestart_When_PlayerDeletesData()
        {
            var ctx = _boot.Context;
            var seed = ctx.Save.Update(d => d with { Xp = 500, Shillings = 40, OwnedPacks = new[] { "pack1" } });
            yield return Until(() => seed.IsCompleted);
            Click(Menu(TitleScreen.Settings));
            yield return Until(() => _boot.Router.Top is SettingsScreen);
            var settings = (SettingsScreen)_boot.Router.Top;
            yield return Capture("Settings_portrait_390x844.jpg", 390, 844);
            Click(Find<Button>(settings, "DeleteData"));
            Assert.IsTrue(settings.DeleteAsking);
            Click(Find<Button>(settings.DialogTemplate.transform, "Confirm"));
            Assert.IsTrue(settings.OnBack(), "nobody leaves in the middle of a deletion");
            Assert.AreSame(settings, _boot.Router.Top);
            yield return Until(() => settings.Question != null);
            Assert.AreEqual(0, _boot.Context.Save.Current.Xp);
            Click(settings.Question.Yes);
            yield return Until(() => _boot == null);
            _boot = null;
            yield return Until(() => UnityEngine.Object.FindFirstObjectByType<Bootstrapper>() is { IsBooted: true });
            _boot = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
            var fresh = _boot.Context.Save.Current;
            Assert.AreEqual((0, 0), (fresh.Xp, fresh.Shillings));
            Assert.IsEmpty(fresh.OwnedPacks, "a restore brings purchases back from the store");
        }

        // ---------- helpers ----------

        private Canvas Canvas => _boot.Router.GetComponentInParent<Canvas>();

        private IEnumerator Capture(string file, int w, int h) =>
            UiCapture.Capture(Canvas, w, h, w > 1000 ? 1 : 2, w > 1000 ? Vector4.zero : new Vector4(0, 0, 47, 34), Path.Combine(UiCapture.ReportsDir("M4"), file));

        private Button Menu(string action) =>
            _boot.Router.Top.GetComponentsInChildren<MenuAction>(false).First(m => m.action == action).GetComponent<Button>();

        private static T Find<T>(Component root, string name) where T : Component
        {
            var found = root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name && c.gameObject.activeInHierarchy)
                        ?? root.GetComponentsInChildren<T>(true).FirstOrDefault(c => c.name == name);
            Assert.IsNotNull(found, $"{typeof(T).Name} '{name}'");
            return found;
        }

        private static void Click(Button b)
        {
            Assert.IsTrue(b.gameObject.activeInHierarchy && b.interactable, $"'{b.name}' clickable");
            b.onClick.Invoke();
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
