#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;

namespace Fogbound.Services
{
    // Platform service boundary (Design Bible §5.4). Implementations: Mock* (Editor/tests), Ugs* (mobile), Steam* (desktop).

    public interface IStorage
    {
        Task<string?> Get(string key);
        Task Set(string key, string json);

        /// <summary>"Delete my data": removes every key on the device and in any cloud copy (and the cloud account).</summary>
        Task DeleteAll();
    }

    public interface IAiActor { Task<SuspectReply> Ask(SuspectAsk req, CancellationToken ct); bool Enabled { get; } }

    /// <summary>
    /// Push-to-talk recognition. <c>lang</c> is a game language ("en", "vi"); callbacks arrive on the main thread.
    /// Exactly one of <c>final</c> / <c>error</c> ends each <see cref="Start"/>; error codes are
    /// <see cref="SpeechErrors"/> values.
    /// </summary>
    public interface ISpeech { bool Available { get; } void Start(string lang, Action<string> partial, Action<string> final, Action<string> error); void Stop(); }

    /// <summary>
    /// Store purchases. Catalog prices come from the store; Buy completes only after server-side receipt verification;
    /// Restore returns every non-consumable the account owns (entitlements are applied by the game).
    /// </summary>
    public interface IPurchases
    {
        Task<IReadOnlyList<Product>> Catalog();
        Task<PurchaseResult> Buy(string id);
        Task<IReadOnlyList<string>> Owned();
        Task<IReadOnlyList<string>> Restore();

        /// <summary>
        /// Raised once per verified, confirmed purchase — including orders the store re-delivers at launch. The game
        /// applies entitlements here (and only here), so a consumable is granted exactly once.
        /// </summary>
        event Action<string> Granted;
    }

    /// <summary>Server-side receipt check (proxy /v1/iap/verify).</summary>
    public interface IReceiptVerifier
    {
        Task<bool> Verify(string store, string productId, string receipt, string transactionId, System.Threading.CancellationToken ct);
    }

    public interface ILeaderboard { Task Submit(string boardId, int score, LeaderboardMeta meta); Task<IReadOnlyList<Entry>> Top(string boardId, int n); }

    public interface IShare { Task Text(string t); Task Image(byte[] png, string t); }

    public interface IAnalytics
    {
        void Event(string name, IDictionary<string, object>? props = null);
        void Milestone(string name);

        /// <summary>Player's choice in Settings ("Share anonymous play statistics"); off stops sending at once.</summary>
        void SetConsent(bool granted);

        /// <summary>Asks the analytics backend to forget this player (part of "Delete my data").</summary>
        void RequestDataDeletion();
    }

    public interface INotify { Task Schedule(string id, DateTime local, string text); Task Cancel(string id); }

    public interface IRemoteConfig { T Get<T>(string key, T fallback); }

    public interface IPlayer { string Id { get; } string Name { get; } string Lang { get; } }

    /// <param name="TitleKey">Localization key in the "ui" table.</param>
    /// <param name="PriceText">Store-formatted price, shown before purchase.</param>
    public sealed record Product(string Id, string TitleKey, string PriceText, bool Consumable);

    public sealed record PurchaseResult(bool Success, string ProductId, string? Error = null);

    public sealed record LeaderboardMeta(bool Assisted, int Questions, string? Date = null);

    public sealed record Entry(int Rank, string PlayerName, int Score, bool Assisted);

    /// <summary>Platform achievements (Steam, Game Center, Play Games; mock in the Editor). Ids are the game's own.</summary>
    public interface IPlatformAchievements { void Unlock(string achievementId); }

    /// <summary>The services one build uses, picked by <see cref="ServiceLocator"/>.</summary>
    public sealed record ServiceSet(
        IStorage Storage,
        IAiActor Ai,
        ISpeech Speech,
        IPurchases Purchases,
        ILeaderboard Leaderboard,
        IShare Share,
        IAnalytics Analytics,
        INotify Notify,
        IRemoteConfig Config,
        IPlayer Player)
    {
        /// <summary>Optional platform achievements; null where the platform has none wired.</summary>
        public IPlatformAchievements? Achievements { get; init; }
    }
}
