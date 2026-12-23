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

        /// <summary>Removes every key on this device, except an unfinished deletion ticket. Cloud copies: <see cref="ICloudCopy"/>.</summary>
        Task DeleteAll();
    }

    /// <summary>Storage that also keeps a copy on a server. Each call throws when it did not succeed.</summary>
    public interface ICloudCopy
    {
        /// <summary>While true nothing is uploaded and nothing is brought back (a deletion is under way).</summary>
        bool Paused { get; set; }
        Task DeleteCloudCopy();
        /// <summary>Removes the anonymous account itself. Nothing on the server can be deleted afterwards.</summary>
        Task DeleteAccount();
    }

    /// <summary>
    /// Phrases answers to free questions. <c>Enabled</c> false (the shipping default) means the build has no live actor:
    /// questions are matched on the device and answered from the written dialogue.
    /// </summary>
    public interface IAiActor { Task<SuspectReply> Ask(SuspectAsk req, CancellationToken ct); bool Enabled { get; } }

    /// <summary>
    /// Push-to-talk recognition. <c>lang</c> is a game language ("en", "vi"); callbacks arrive on the main thread.
    /// Exactly one of <c>final</c> / <c>error</c> ends each <see cref="Start"/>; error codes are
    /// <see cref="SpeechErrors"/> values.
    /// </summary>
    /// <remarks>An implementation that sends audio off the device also implements <see cref="ICloudSpeech"/>.</remarks>
    public interface ISpeech { bool Available { get; } void Start(string lang, Action<string> partial, Action<string> final, Action<string> error); void Stop(); }

    /// <summary>Marks recognition that leaves the device: the consent sheet comes first.</summary>
    public interface ICloudSpeech { }

    public interface ILeaderboard { Task Submit(string boardId, int score, LeaderboardMeta meta); Task<IReadOnlyList<Entry>> Top(string boardId, int n); }

    /// <summary>The system share sheet. The two flags hide the Share buttons this platform cannot serve (never a dead button).</summary>
    public interface IShare { bool Available { get; } bool Images { get; } Task Text(string t); Task Image(byte[] png, string t); }

    public interface IAnalytics
    {
        void Event(string name, IDictionary<string, object>? props = null);
        void Milestone(string name);

        /// <summary>True when events would leave the device: the player is then asked first.</summary>
        bool AsksConsent { get; }

        /// <summary>Player's choice in Settings ("Share anonymous play statistics"); off stops sending at once.</summary>
        void SetConsent(bool granted);

        /// <summary>Asks the analytics backend to forget this player (part of "Delete my data"). Throws when it could not be asked.</summary>
        void RequestDataDeletion();
    }

    public interface INotify { Task Schedule(string id, DateTime local, string text); Task Cancel(string id); }

    public interface IRemoteConfig { T Get<T>(string key, T fallback); }

    public interface IPlayer { string Id { get; } string Name { get; } string Lang { get; } }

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

        /// <summary>What this binary may do (channel, server addresses). Unset = the safe release reading.</summary>
        public BuildProfile Build { get; init; } = BuildProfile.Safe;
    }
}
