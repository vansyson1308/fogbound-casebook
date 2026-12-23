#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Fogbound.Core
{
    /// <summary>One place that holds the player's data, and how to clear it. <see cref="Run"/> throws when it did not succeed.</summary>
    public sealed record DeletionStep(string Id, Func<CancellationToken, Task> Run);

    /// <summary>An unfinished "Delete my data": survives restarts so every remaining place is tried again.</summary>
    public sealed record DeletionTicket
    {
        /// <summary>Device-only storage key; never mirrored to the cloud.</summary>
        public const string StorageKey = "fogbound_deletion_v1";

        public long RequestedAtMs { get; init; }
        public IReadOnlyList<string> Remaining { get; init; } = Array.Empty<string>();

        /// <summary>The stored form; null means nothing is left to delete.</summary>
        public static string Store(DeletionTicket? ticket) => ticket == null ? "null" : ticket.ToJson();

        public string ToJson() => JsonConvert.SerializeObject(this);

        /// <summary>An unreadable ticket means "everything is still to be done", never "done".</summary>
        public static DeletionTicket? FromJson(string? json, IEnumerable<string> allSteps)
        {
            // "null" is what a finished deletion leaves behind.
            if (string.IsNullOrWhiteSpace(json) || json!.Trim() == "null") return null;
            try
            {
                var t = JsonConvert.DeserializeObject<DeletionTicket>(json!);
                if (t?.Remaining != null) return t;
            }
            catch (JsonException)
            {
                // Fall through to the full list.
            }
            return new DeletionTicket { Remaining = allSteps.ToArray() };
        }
    }

    public sealed record DeletionReport(IReadOnlyList<string> Done, IReadOnlyList<string> Remaining)
    {
        public bool Complete => Remaining.Count == 0;
    }

    /// <summary>
    /// Clears every place in order and remembers what is left. The order matters: the account comes last among the
    /// remote steps because the others need it to prove whose data they are deleting.
    /// </summary>
    public static class DataDeletion
    {
        public static async Task<DeletionReport> Run(DeletionTicket ticket, IReadOnlyList<DeletionStep> steps, string accountStep,
            Func<DeletionTicket?, Task> saveTicket, CancellationToken ct)
        {
            var remaining = steps.Where(s => ticket.Remaining.Contains(s.Id)).Select(s => s.Id).ToList();
            var done = new List<string>();
            await saveTicket(ticket with { Remaining = remaining.ToArray() });
            foreach (var step in steps.Where(s => ticket.Remaining.Contains(s.Id)))
            {
                // Without the account nothing that is left could be deleted any more, so it waits for the rest.
                if (step.Id == accountStep && remaining.Count > 1) continue;
                try
                {
                    await step.Run(ct);
                }
                catch (Exception)
                {
                    continue;
                }
                remaining.Remove(step.Id);
                done.Add(step.Id);
                await saveTicket(ticket with { Remaining = remaining.ToArray() });
            }
            if (remaining.Count == 0) await saveTicket(null);
            return new DeletionReport(done, remaining);
        }
    }
}
