#nullable enable
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Fogbound.Services
{
    /// <summary>
    /// An actor that sends the player's words off the device. Such an actor needs the consent sheet before its first
    /// call (Apple 5.1.2(i), Design Bible §2.9) and accepts "Report this reply".
    /// </summary>
    public interface IRemoteActor
    {
        Task Report(ReplyReport report, CancellationToken ct);

        /// <summary>Deletes this device's turn logs and reports on the proxy. Returns how many records were removed.</summary>
        Task<int> DeleteMyData(CancellationToken ct);
    }

    public sealed record ReplyReport(string CaseId, string SuspectId, int Turn, string Reason, string Reply);

    /// <summary>The actor could not answer (network, timeout, rate limit, budget, refusal). Costs the player nothing.</summary>
    public sealed class ActorUnavailableException : Exception
    {
        public ActorUnavailableException(string reason, Exception? inner = null) : base(reason, inner)
        {
            Reason = reason;
        }

        public string Reason { get; }
    }
}
