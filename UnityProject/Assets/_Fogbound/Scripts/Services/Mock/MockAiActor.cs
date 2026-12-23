#nullable enable
using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;

namespace Fogbound.Services
{
    /// <summary>
    /// Test double for the live actor (Editor and tests only; device builds never use it): answers from the case's own topics by alias match, otherwise a
    /// fallback line. It obeys the same contract as the live actor (facts ⊆ revealable, topicId ∈ offered topics ∪ none).
    /// </summary>
    public sealed class MockAiActor : IAiActor
    {
        private readonly Func<string, CaseData?> _resolveCase;

        public MockAiActor(Func<string, CaseData?> resolveCase)
        {
            _resolveCase = resolveCase ?? throw new ArgumentNullException(nameof(resolveCase));
        }

        public bool Enabled => true;

        public Task<SuspectReply> Ask(SuspectAsk req, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var c = _resolveCase(req.CaseId) ?? throw new InvalidOperationException($"MockAiActor: unknown case '{req.CaseId}'.");
            var line = Normalise(req.Line);
            var offered = req.Topics.Select(t => t.Id).ToHashSet();
            var topic = c.Topics
                .Where(t => offered.Contains(t.Id) && t.Suspect == req.SuspectId)
                .FirstOrDefault(t => t.Aliases.Any(a => a.Length > 0 && line.Contains(Normalise(a))));

            if (topic != null)
            {
                var revealable = req.Revealable.Select(f => f.Id).ToHashSet();
                return Task.FromResult(new SuspectReply
                {
                    Reply = PerVariant.Get(topic.Answer, req.Variant) ?? "",
                    Facts = topic.Reveals.For(req.Variant).Where(revealable.Contains).ToArray(),
                    TopicId = topic.Id,
                });
            }

            var fallbacks = c.Suspect(req.SuspectId)?.FallbackLines ?? Array.Empty<string>();
            return Task.FromResult(new SuspectReply
            {
                Reply = fallbacks.Count > 0 ? fallbacks[req.History.Count % fallbacks.Count] : "",
                Intent = ReplyIntents.Offtopic,
            });
        }

        private static string Normalise(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s.ToLowerInvariant())
                sb.Append(char.IsLetterOrDigit(ch) || char.IsWhiteSpace(ch) ? ch : ' ');
            return " " + string.Join(" ", sb.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)) + " ";
        }
    }
}
