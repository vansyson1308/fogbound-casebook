#nullable enable
using System.Threading.Tasks;
using Fogbound.Core;

namespace Fogbound.Services
{
    /// <summary>
    /// The save on this device. DECISION: file I/O is synchronous and the returned tasks are already completed. Saves are
    /// a few KB, and a completed task really means "on disk", which purchases rely on. A failed write throws.
    /// </summary>
    public sealed class LocalStorage : IStorage
    {
        /// <summary>DECISION: kept from the first builds so existing saves are still found.</summary>
        public const string FolderName = "mock_storage";

        private readonly FileKeyValueStore _files;

        public LocalStorage(string directory) => _files = new FileKeyValueStore(directory);

        public Task<string?> Get(string key) => Task.FromResult(_files.Read(key));

        public Task Set(string key, string json)
        {
            _files.Write(key, json);
            return Task.CompletedTask;
        }

        public Task DeleteAll()
        {
            _files.DeleteAll(key => key == DeletionTicket.StorageKey);
            return Task.CompletedTask;
        }

        public void Delete(string key) => _files.Delete(key);
    }

    /// <summary>
    /// The shipping answer to free questions when a build has no live AI: nothing leaves the device. The case screen
    /// matches the line against the case's own questions and otherwise plays one of the suspect's written lines.
    /// </summary>
    public sealed class WrittenDialogue : IAiActor
    {
        public bool Enabled => false;

        public Task<SuspectReply> Ask(SuspectAsk req, System.Threading.CancellationToken ct) =>
            throw new ActorUnavailableException("disabled");
    }
}
