#nullable enable
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using NUnit.Framework;

namespace Fogbound.Tests.Core
{
    /// <summary>
    /// The sale acceptance matrix (docs/release/COMMERCE_REPORT.md) against a scripted store and server. Simulated: these
    /// prove the game's own logic, never a real Apple or Google purchase.
    /// </summary>
    public class PurchaseCoordinatorTests
    {
        private const string Pack = "pack1_lamplighter";
        private StoreAccount _account = null!;
        private FakeServer _server = null!;
        private Disk _disk = null!;

        [SetUp]
        public void SetUp()
        {
            _account = new StoreAccount();
            _server = new FakeServer(_account);
            _disk = new Disk();
        }

        private AppRun Run() => new AppRun(_disk, _account, _server);
        private static T Now<T>(Task<T> t)
        {
            Assert.IsTrue(t.IsCompleted, "finished without waiting");
            return t.GetAwaiter().GetResult();
        }
        private static void Now(Task t)
        {
            Assert.IsTrue(t.IsCompleted, "finished without waiting");
            t.GetAwaiter().GetResult();
        }
        private static readonly CancellationToken None = CancellationToken.None;

        [Test]
        public void Should_VerifySaveThenFinalize_When_Bought()
        {
            var app = Run();
            var r = Now(app.Purchases.Buy(Pack, None));
            Assert.AreEqual(BuyStatus.Owned, r.Status);
            Assert.IsTrue(app.OwnsPack);
            Assert.IsTrue(_account.Transactions.Single().Finalized);
            Assert.AreEqual((1, 1), (_account.Charges, app.Grants.Count(g => g.IsNew)));
            Assert.IsTrue(Run().OwnsPack, "on disk, not only in memory");
            StringAssert.DoesNotContain("receipt", _disk.Json);
            StringAssert.DoesNotContain("\"tx1\"", _disk.Json);
        }

        [Test]
        public void Should_ChargeAndGrantOnce_When_TappedTwiceAndCallbacksRepeat()
        {
            var app = Run();
            app.Store.DuplicateCallbacks = 4;
            app.Store.Next = Tap.Nothing;
            var first = app.Purchases.Buy(Pack, None);
            var second = app.Purchases.Buy(Pack, None);
            Assert.AreSame(first, second, "the second tap joins the first purchase");
            var tx = new StoreAccount.Tx { Id = "tx1", ProductId = Pack };
            _account.Transactions.Add(tx);
            app.Store.Deliver(tx);
            Assert.AreEqual(BuyStatus.Owned, Now(first).Status);
            Assert.AreEqual(1, tx.FinalizeCalls);
            Assert.AreEqual(1, app.Grants.Count(g => g.IsNew), "one business conversion");
            Assert.AreEqual(BuyStatus.AlreadyOwned, Now(app.Purchases.Buy(Pack, None)).Status);
        }

        [Test]
        public void Should_NotUnlockOrFinalize_When_Cancelled()
        {
            var app = Run();
            app.Store.Next = Tap.Cancel;
            Assert.AreEqual(BuyStatus.Cancelled, Now(app.Purchases.Buy(Pack, None)).Status);
            Assert.IsFalse(app.OwnsPack);
            Assert.AreEqual(0, _account.Charges);
            app.Store.Next = Tap.Pay;
            Assert.AreEqual(BuyStatus.Owned, Now(app.Purchases.Buy(Pack, None)).Status, "a later try works");
        }

        [Test]
        public void Should_WaitThenDeliver_When_PaymentDeferredAndApprovedLater()
        {
            var app = Run();
            app.Store.Next = Tap.Defer;
            Assert.AreEqual(BuyStatus.Deferred, Now(app.Purchases.Buy(Pack, None)).Status);
            Assert.IsFalse(app.OwnsPack, "no unlock before payment");
            Assert.IsFalse(_account.Transactions.Single().Finalized);
            app.Store.Approve(_account.Transactions.Single());
            Assert.IsTrue(app.OwnsPack);
        }

        [Test]
        public void Should_DeliverAtNextLaunch_When_ApprovedWhileAppClosed()
        {
            var app = Run();
            app.Store.Next = Tap.Defer;
            Now(app.Purchases.Buy(Pack, None));
            _account.Transactions.Single().Deferred = false;
            var next = Run();
            Now(next.Purchases.Reconcile(None));
            Assert.IsTrue(next.OwnsPack);
        }

        // ---------- killed at every boundary ----------

        [Test]
        public void Should_Converge_When_KilledDuringVerification()
        {
            var app = Run();
            _server.Hang = true;
            Assert.IsFalse(app.Purchases.Buy(Pack, None).IsCompleted);
            _server.Hang = false;
            AssertRecovers();
        }

        [Test]
        public void Should_Converge_When_KilledAfterVerificationBeforeSave()
        {
            var app = Run();
            _disk.WriteHangs = true;
            Assert.IsFalse(app.Purchases.Buy(Pack, None).IsCompleted);
            Assert.IsFalse(_account.Transactions.Single().Finalized, "never finalized before the save is on disk");
            _disk.WriteHangs = false;
            AssertRecovers();
        }

        [Test]
        public void Should_Converge_When_KilledAfterSaveBeforeFinalize()
        {
            var app = Run();
            app.Store.FinalizeHangs = true;
            Assert.IsFalse(app.Purchases.Buy(Pack, None).IsCompleted);
            Assert.AreEqual(1, _disk.Writes);
            AssertRecovers(expectNewGrant: false);
        }

        [Test]
        public void Should_KeepOrderOpenAndRecover_When_DiskFull()
        {
            var app = Run();
            _disk.Full = true;
            var r = Now(app.Purchases.Buy(Pack, None));
            Assert.AreEqual((BuyStatus.Processing, "save_failed"), (r.Status, r.Reason));
            Assert.IsFalse(_account.Transactions.Single().Finalized);
            _disk.Full = false;
            Assert.IsTrue(Now(app.Purchases.Buy(Pack, None)).Success, "same session, no second payment");
            Now(app.Purchases.Reconcile(None));
            Assert.AreEqual(1, _account.Charges);
            Assert.IsTrue(Run().OwnsPack, "saved in the end");
            Assert.IsTrue(_account.Transactions.Single().Finalized);
            Assert.AreEqual(1, app.Grants.Count(g => g.IsNew));
        }

        private void AssertRecovers(bool expectNewGrant = true)
        {
            var next = Run();
            Now(next.Purchases.Reconcile(None));
            Assert.IsTrue(next.OwnsPack);
            Assert.IsTrue(Run().OwnsPack);
            Assert.AreEqual(1, _account.Charges);
            Assert.IsTrue(_account.Transactions.Single().Finalized);
            Assert.AreEqual(expectNewGrant ? 1 : 0, next.Grants.Count(g => g.IsNew));
            Assert.AreEqual(BuyStatus.AlreadyOwned, Now(next.Purchases.Buy(Pack, None)).Status);
        }

        // ---------- outages and refusals ----------

        [Test]
        public void Should_NotGrantAndNotChargeAgain_When_ServerDown()
        {
            var app = Run();
            _server.FailFirst = 99;
            var r = Now(app.Purchases.Buy(Pack, None));
            Assert.AreEqual(BuyStatus.Processing, r.Status);
            Assert.AreEqual(3, _server.Calls, "bounded");
            Assert.IsFalse(app.OwnsPack);
            Assert.IsFalse(_account.Transactions.Single().Finalized);
            _server.FailFirst = 0;
            Assert.AreEqual(BuyStatus.Owned, Now(app.Purchases.Buy(Pack, None)).Status);
            Assert.AreEqual(1, _account.Charges, "the open order is delivered, not sold again");
        }

        [Test]
        public void Should_RideOutAShortOutage_When_ServerReturns()
        {
            var app = Run();
            _server.FailFirst = 2;
            Assert.AreEqual(BuyStatus.Owned, Now(app.Purchases.Buy(Pack, None)).Status);
            CollectionAssert.AreEqual(new[] { 1.0, 2.0 }, app.Waits.Select(w => w.TotalSeconds).ToArray());
        }

        [Test]
        public void Should_LeaveOrderAlone_When_ServerRejects()
        {
            var app = Run();
            _server.Override = new Verification(VerifyState.Rejected, Pack, Reason: "wrong_bundle");
            var r = Now(app.Purchases.Buy(Pack, None));
            Assert.AreEqual((BuyStatus.Rejected, "wrong_bundle"), (r.Status, r.Reason));
            Assert.AreEqual(1, _server.Calls, "definitive answers are not retried");
            Assert.IsFalse(app.OwnsPack);
            Assert.IsFalse(_account.Transactions.Single().Finalized);
        }

        [TestCase("", "ent-1")]
        [TestCase("hints_10", "ent-1")]
        [TestCase(Pack, "")]
        public void Should_NotGrant_When_ServerAnswerDoesNotMatchTheOrder(string product, string entitlement)
        {
            var app = Run();
            _server.Override = new Verification(VerifyState.Owned, product, entitlement, "production");
            Assert.AreEqual(BuyStatus.Processing, Now(app.Purchases.Buy(Pack, None)).Status);
            Assert.IsFalse(app.OwnsPack);
        }

        [Test]
        public void Should_RetryFinalize_When_StoreRefusesOnce()
        {
            var app = Run();
            app.Store.FinalizeFailures = 1;
            Assert.AreEqual(BuyStatus.Owned, Now(app.Purchases.Buy(Pack, None)).Status);
            Assert.IsTrue(_account.Transactions.Single().Finalized);
        }

        [Test]
        public void Should_FinalizeAtNextLaunch_When_StoreKeepsRefusing()
        {
            var app = Run();
            app.Store.FinalizeFailures = 99;
            Assert.AreEqual(BuyStatus.Owned, Now(app.Purchases.Buy(Pack, None)).Status, "the player has what they paid for");
            Assert.IsFalse(_account.Transactions.Single().Finalized);
            Now(Run().Purchases.Reconcile(None));
            Assert.IsTrue(_account.Transactions.Single().Finalized);
        }

        [Test]
        public void Should_GiveTheShopBackAndStillDeliver_When_PaymentSheetNeverAnswers()
        {
            var app = new AppRun(_disk, _account, _server, _ => Task.CompletedTask);
            app.Store.Next = Tap.Nothing;
            var r = Now(app.Purchases.Buy(Pack, None));
            Assert.AreEqual((BuyStatus.Processing, "sheet_timeout"), (r.Status, r.Reason));
            var tx = new StoreAccount.Tx { Id = "tx1", ProductId = Pack };
            _account.Transactions.Add(tx);
            app.Store.Deliver(tx);
            Assert.IsTrue(app.OwnsPack, "a late payment is still honoured");
        }

        // ---------- catalog ----------

        [Test]
        public void Should_ShowNoPriceAndSellNothing_When_StoreHasNoPrice()
        {
            foreach (var broken in new Action<ScriptedStore>[] { s => s.Price = "", s => s.Products = StoreCallStatus.TimedOut, s => s.ConnectResult = new StoreCall(StoreCallStatus.Unavailable) })
            {
                var app = Run();
                broken(app.Store);
                Assert.IsFalse(Now(app.Purchases.Catalog(None)).Available);
                Assert.AreEqual(BuyStatus.Unavailable, Now(app.Purchases.Buy(Pack, None)).Status);
            }
            Assert.AreEqual(0, _account.Charges);
        }

        [Test]
        public void Should_ReconnectOnNextVisit_When_FirstConnectionFailed()
        {
            var app = Run();
            app.Store.ConnectResult = new StoreCall(StoreCallStatus.Unavailable);
            Assert.IsFalse(Now(app.Purchases.Catalog(None)).Available);
            app.Store.ConnectResult = StoreCall.Success;
            var c = Now(app.Purchases.Catalog(None));
            Assert.IsTrue(c.Available);
            CollectionAssert.AreEqual(new[] { Pack }, c.Products.Select(p => p.ProductId).ToArray(), "only what this release sells");
        }

        [TestCase("hints_10")]
        [TestCase("seasonal_xmas")]
        [TestCase("nope")]
        public void Should_RefuseToStartPayment_When_ProductNotOnSale(string id)
        {
            var app = Run();
            Assert.AreEqual(BuyStatus.Unavailable, Now(app.Purchases.Buy(id, None)).Status);
            Assert.AreEqual(0, _account.Charges);
        }

        [Test]
        public void Should_NeverCreditAConsumable_When_OneIsDelivered()
        {
            var app = Run();
            var tx = new StoreAccount.Tx { Id = "h1", ProductId = "hints_10" };
            _account.Transactions.Add(tx);
            app.Store.Deliver(tx);
            Now(app.Purchases.Restore(None));
            Assert.AreEqual(0, app.Save.HintsOwned);
        }

        // ---------- restore ----------

        [Test]
        public void Should_RestoreWithoutPaying_When_ReinstalledOrOnASecondDevice()
        {
            Now(Run().Purchases.Buy(Pack, None));
            _disk = new Disk();
            var app = Run();
            Assert.IsFalse(app.OwnsPack);
            var r = Now(app.Purchases.Restore(None));
            Assert.AreEqual(RestoreStatus.Restored, r.Status);
            CollectionAssert.AreEqual(new[] { Pack }, r.Restored);
            Assert.IsTrue(app.OwnsPack);
            Assert.AreEqual((1, GrantSource.Restore), (_account.Charges, app.Grants.Single().Source));
            Assert.AreEqual(RestoreStatus.AlreadyHere, Now(app.Purchases.Restore(None)).Status);
            Assert.AreEqual(1, app.Grants.Count(g => g.IsNew), "no second grant");
        }

        [Test]
        public void Should_RecoverInsteadOfCharging_When_BuyingWhatTheAccountAlreadyOwns()
        {
            Now(Run().Purchases.Buy(Pack, None));
            _disk = new Disk();
            var app = Run();
            Assert.AreEqual(BuyStatus.AlreadyOwned, Now(app.Purchases.Buy(Pack, None)).Status);
            Assert.IsTrue(app.OwnsPack);
            Assert.AreEqual(1, _account.Charges);
        }

        [Test]
        public void Should_KeepWaitingAndRestore_When_StoreAnswersAfterSeveralSeconds()
        {
            Now(Run().Purchases.Buy(Pack, None));
            _disk = new Disk();
            var app = Run();
            var gate = new TaskCompletionSource<bool>();
            app.Store.OrdersGate = gate.Task;
            var restore = app.Purchases.Restore(None);
            Assert.IsFalse(restore.IsCompleted, "no early 'nothing found'");
            gate.SetResult(true);
            Assert.IsTrue(SpinWait.SpinUntil(() => restore.IsCompleted, 2000));
            Assert.AreEqual(RestoreStatus.Restored, restore.Result.Status);
        }

        [Test]
        public void Should_SayNothingFoundOnly_When_TheStoreReallyFinishedLooking()
        {
            Assert.AreEqual(RestoreStatus.NothingFound, Now(Run().Purchases.Restore(None)).Status);
            var slow = Run();
            slow.Store.Orders = StoreCallStatus.TimedOut;
            Assert.AreEqual(RestoreStatus.TimedOut, Now(slow.Purchases.Restore(None)).Status);
            var declined = Run();
            declined.Store.SyncResult = new StoreCall(StoreCallStatus.Unavailable, "sign_in_cancelled");
            Assert.AreEqual(RestoreStatus.Unavailable, Now(declined.Purchases.Restore(None)).Status);
        }

        [Test]
        public void Should_SayStillChecking_When_RestoreCannotReachTheServer()
        {
            Now(Run().Purchases.Buy(Pack, None));
            _disk = new Disk();
            var app = Run();
            _server.FailFirst = 99;
            Assert.AreEqual(RestoreStatus.Processing, Now(app.Purchases.Restore(None)).Status);
            Assert.IsFalse(app.OwnsPack);
            _server.FailFirst = 0;
            Assert.AreEqual(RestoreStatus.Restored, Now(app.Purchases.Restore(None)).Status);
        }

        // ---------- refunds and accounts ----------

        [Test]
        public void Should_TakeBackThePackButKeepProgress_When_Refunded()
        {
            var app = Run();
            Now(app.Purchases.Buy(Pack, None));
            app.Save = app.Save with { Xp = 120, Cases = new System.Collections.Generic.Dictionary<string, CaseProgress> { ["c04_lamplighter_1"] = new CaseProgress { Solved = true } } };
            _account.Transactions.Single().Refunded = true;
            Now(app.Purchases.Reconcile(None));
            Assert.IsFalse(app.OwnsPack);
            CollectionAssert.AreEqual(new[] { Pack }, app.Revocations);
            Assert.AreEqual((120, true), (app.Save.Xp, app.Save.Cases["c04_lamplighter_1"].Solved));
            Assert.AreEqual(BuyStatus.Owned, Now(app.Purchases.Buy(Pack, None)).Status, "may be bought again");
            Assert.AreEqual(2, _account.Charges);
            Now(app.Purchases.Reconcile(None));
            Assert.IsTrue(app.OwnsPack, "the old refund does not touch the new purchase");
        }

        [Test]
        public void Should_KeepThePack_When_OfflineOrServerDownOrStoreListEmpty()
        {
            Now(Run().Purchases.Buy(Pack, None));
            _server.StatusDown = true;
            var offline = Run();
            offline.Store.ConnectResult = new StoreCall(StoreCallStatus.Unavailable);
            Now(offline.Purchases.Reconcile(None));
            Assert.IsTrue(offline.OwnsPack);
            Assert.IsEmpty(offline.Revocations);
        }

        [Test]
        public void Should_CheckTheRecordedRight_When_StoreAccountChanged()
        {
            Now(Run().Purchases.Buy(Pack, None));
            var bought = _account;
            var other = new StoreAccount();
            _server = new FakeServer(bought, other);
            var app = new AppRun(_disk, other, _server);
            Now(app.Purchases.Reconcile(None));
            Assert.IsTrue(app.OwnsPack, "bought on this device and still paid for");
            bought.Transactions.Single().Refunded = true;
            Now(app.Purchases.Reconcile(None));
            Assert.IsFalse(app.OwnsPack, "a refund on the first account is honoured");
            Assert.AreEqual(RestoreStatus.NothingFound, Now(app.Purchases.Restore(None)).Status, "the second account owns nothing");
        }

        [Test]
        public void Should_NoticeAndReconnect_When_StoreConnectionIsLostLater()
        {
            var app = Run();
            Assert.IsTrue(Now(app.Purchases.Catalog(None)).Available);
            app.Store.Lost = true;
            Assert.IsFalse(Now(app.Purchases.Catalog(None)).Available, "an earlier success is not remembered");
            app.Store.Lost = false;
            Assert.AreEqual(BuyStatus.Owned, Now(app.Purchases.Buy(Pack, None)).Status);
        }

        [Test]
        public async Task Should_AskTheStoreOneAtATime_When_RestoreMeetsReconcile()
        {
            Now(Run().Purchases.Buy(Pack, None));
            _disk = new Disk();
            var app = Run();
            var slow = new TaskCompletionSource<bool>();
            app.Store.OrdersGate = slow.Task;
            var reconcile = app.Purchases.Reconcile(None);
            var restore = app.Purchases.Restore(None);
            Assert.IsFalse(restore.IsCompleted);
            slow.SetResult(true);
            await reconcile;
            Assert.That((await restore).Status, Is.EqualTo(RestoreStatus.Restored).Or.EqualTo(RestoreStatus.AlreadyHere));
            Assert.IsTrue(app.OwnsPack);
            Assert.AreEqual(1, app.Store.OrdersOpenAtOnce);
        }

        [Test]
        public async Task Should_StillConnect_When_TheScreenThatAskedFirstCloses()
        {
            var app = Run();
            var gone = new CancellationTokenSource();
            gone.Cancel();
            Assert.CatchAsync<OperationCanceledException>(() => app.Purchases.Catalog(gone.Token));
            Assert.IsTrue((await app.Purchases.Catalog(None)).Available);
        }

        [Test]
        public void Should_GiveNothing_When_CommerceIsNotConfigured()
        {
            var none = new UnavailablePurchases();
            Assert.IsFalse(none.Configured);
            Assert.IsFalse(Now(none.Catalog(None)).Available);
            Assert.AreEqual(BuyStatus.Unavailable, Now(none.Buy(Pack, None)).Status);
            Assert.AreEqual(RestoreStatus.Unavailable, Now(none.Restore(None)).Status);
        }
    }
}
