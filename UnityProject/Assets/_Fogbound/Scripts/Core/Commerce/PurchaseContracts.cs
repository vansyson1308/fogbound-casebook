#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Fogbound.Core
{
    // The commerce boundary (docs/release/COMMERCE_CONTRACT.md). Pure C#: the store SDK and the network sit behind
    // IStoreGateway and IEntitlementVerifier, so every crash and outage path is testable without Unity or a store.

    /// <summary>One store transaction as the platform SDK reports it.</summary>
    /// <param name="Handle">The SDK's own order object, needed to finalize; opaque to the game.</param>
    public sealed record StoreOrder(string ProductId, string TransactionId, string Receipt = "", string? Jws = null, object? Handle = null);

    /// <summary>A product as the store describes it. <paramref name="PriceText"/> is the store's own localized price.</summary>
    public sealed record StoreListing(string ProductId, string PriceText, bool Consumable);

    public enum StoreCallStatus { Ok, Unavailable, TimedOut }

    public sealed record StoreCall(StoreCallStatus Status, string Error = "")
    {
        public static readonly StoreCall Success = new StoreCall(StoreCallStatus.Ok);
        public bool Ok => Status == StoreCallStatus.Ok;
    }

    public sealed record ProductsFetch(StoreCallStatus Status, IReadOnlyList<StoreListing> Products, string Error = "");

    /// <summary>A completed read of the store account's orders. When <see cref="Status"/> is not Ok the lists mean nothing.</summary>
    public sealed record OrdersFetch(StoreCallStatus Status, IReadOnlyList<StoreOrder> Confirmed, IReadOnlyList<StoreOrder> Pending, string Error = "")
    {
        public static OrdersFetch Failed(StoreCallStatus status, string error) =>
            new OrdersFetch(status, Array.Empty<StoreOrder>(), Array.Empty<StoreOrder>(), error);
    }

    public enum StoreFailureKind { Cancelled, AlreadyOwned, Unavailable, Other }

    public sealed record StoreFailure(string ProductId, StoreFailureKind Kind, string Error = "");

    /// <summary>The platform store (Unity IAP on devices, a scripted store in tests). Every call ends: Ok, Unavailable or TimedOut.</summary>
    public interface IStoreGateway
    {
        /// <summary>"apple", "google" or "mock".</summary>
        string Store { get; }
        Task<StoreCall> Connect(CancellationToken ct);
        Task<ProductsFetch> FetchProducts(IReadOnlyList<StoreProduct> products, CancellationToken ct);
        Task<OrdersFetch> FetchOrders(CancellationToken ct);
        /// <summary>Asks the store to refresh this account's transactions (App Store sync, Play query). May show a sign-in.</summary>
        Task<StoreCall> SyncAccount(CancellationToken ct);
        /// <summary>Opens the payment sheet. The result arrives through the events below.</summary>
        void StartPurchase(string productId);
        /// <summary>Tells the store the purchase was delivered (App Store finish, Play acknowledge). Call only after a durable grant.</summary>
        Task<StoreCall> Finalize(StoreOrder order, CancellationToken ct);

        /// <summary>Paid and waiting to be delivered, including orders the store re-delivers after a restart.</summary>
        event Action<StoreOrder>? OrderPaid;
        /// <summary>Waiting for approval or payment (Ask to Buy, cash payment).</summary>
        event Action<string>? OrderDeferred;
        event Action<StoreFailure>? PurchaseFailed;
    }

    public enum VerifyState { Owned, Pending, Revoked, Rejected, Retry }

    public sealed record Verification(VerifyState State, string ProductId = "", string EntitlementId = "", string Environment = "", string Reason = "", int RetryAfterSec = 0)
    {
        public static Verification RetryLater(string reason, int afterSec = 0) => new Verification(VerifyState.Retry, Reason: reason, RetryAfterSec: afterSec);
    }

    public enum RightState { Owned, Revoked, Unknown }

    /// <summary>The server that asks Apple or Google. Implementations turn every network problem into <see cref="VerifyState.Retry"/>.</summary>
    public interface IEntitlementVerifier
    {
        Task<Verification> Verify(string store, StoreOrder order, CancellationToken ct);
        /// <summary>Current state per entitlement id, or null when the server could not answer.</summary>
        Task<IReadOnlyDictionary<string, RightState>?> Status(IReadOnlyList<string> entitlementIds, CancellationToken ct);
    }

    /// <summary>What the device remembers about one verified right. No receipt, token or store transaction id.</summary>
    public sealed record EntitlementRecord
    {
        public string EntitlementId { get; init; } = "";
        public string Store { get; init; } = "";
        public string Environment { get; init; } = "";
        public long GrantedAtMs { get; init; }
    }

    /// <summary>Durable entitlements. <see cref="Grant"/> completes only after the change is on disk, and throws when it is not.</summary>
    public interface IEntitlementJournal
    {
        IReadOnlyDictionary<string, EntitlementRecord> Records { get; }
        bool Owns(string productId);
        /// <summary>True when the right is new on this device (drives the one business conversion).</summary>
        Task<bool> Grant(string productId, EntitlementRecord record);
        /// <summary>Removes the right only if it rests on this entitlement (a later repurchase is untouched). Progress stays.</summary>
        Task<bool> Revoke(string productId, string entitlementId);
    }

    public enum BuyStatus
    {
        /// <summary>Verified, saved and delivered.</summary>
        Owned,
        AlreadyOwned,
        Cancelled,
        /// <summary>Waiting for approval or payment; delivered automatically later.</summary>
        Deferred,
        /// <summary>Paid, but the check or the save has not finished. The order stays open and is retried.</summary>
        Processing,
        Unavailable,
        Rejected,
        Revoked,
        Failed,
    }

    public sealed record BuyResult(BuyStatus Status, string ProductId, string Reason = "")
    {
        public bool Success => Status == BuyStatus.Owned || Status == BuyStatus.AlreadyOwned;
    }

    public enum RestoreStatus { Restored, AlreadyHere, NothingFound, Processing, Unavailable, TimedOut }

    public sealed record RestoreResult(RestoreStatus Status, IReadOnlyList<string> Restored, string Reason = "");

    public sealed record CatalogResult(StoreCallStatus Status, IReadOnlyList<StoreListing> Products)
    {
        public bool Available => Status == StoreCallStatus.Ok && Products.Count > 0;
    }

    public enum GrantSource { Purchase, Restore }

    public sealed record GrantInfo(string ProductId, bool IsNew, GrantSource Source, string Environment);

    /// <summary>What screens use. Backed by <see cref="PurchaseCoordinator"/> for real, sandbox and scripted stores alike.</summary>
    public interface IPurchases
    {
        /// <summary>False when this build has no working commerce configuration: the shop closes, the free game plays on.</summary>
        bool Configured { get; }
        void Attach(IEntitlementJournal journal);
        Task<CatalogResult> Catalog(CancellationToken ct);
        Task<BuyResult> Buy(string productId, CancellationToken ct);
        Task<RestoreResult> Restore(CancellationToken ct);
        /// <summary>Finishes interrupted purchases and re-checks recorded rights. Safe to call at every launch and resume.</summary>
        Task Reconcile(CancellationToken ct);
        event Action<GrantInfo>? Granted;
        event Action<string>? Revoked;
    }

    /// <summary>No commerce in this build. Nothing can be bought, and nothing pretends to be.</summary>
    public sealed class UnavailablePurchases : IPurchases
    {
        public bool Configured => false;
        public void Attach(IEntitlementJournal journal) { }
        public Task<CatalogResult> Catalog(CancellationToken ct) => Task.FromResult(new CatalogResult(StoreCallStatus.Unavailable, Array.Empty<StoreListing>()));
        public Task<BuyResult> Buy(string productId, CancellationToken ct) => Task.FromResult(new BuyResult(BuyStatus.Unavailable, productId, "not_configured"));
        public Task<RestoreResult> Restore(CancellationToken ct) => Task.FromResult(new RestoreResult(RestoreStatus.Unavailable, Array.Empty<string>(), "not_configured"));
        public Task Reconcile(CancellationToken ct) => Task.CompletedTask;
        public event Action<GrantInfo>? Granted { add { } remove { } }
        public event Action<string>? Revoked { add { } remove { } }
    }
}
