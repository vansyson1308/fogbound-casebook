#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Fogbound.Core
{
    /// <summary>
    /// Stage 2 of the dialogue pipeline (Design Bible §2.3): the same normalised line to the same suspect in the same
    /// state (case, variant, language, revealable set) replays the earlier validated model reply instead of a new call.
    /// Least-recently-used, bounded. Only model replies are stored — never fallbacks.
    /// </summary>
    public sealed class ReplyCache
    {
        private readonly int _capacity;
        private readonly Dictionary<string, LinkedListNode<(string key, SuspectReply reply)>> _map =
            new Dictionary<string, LinkedListNode<(string, SuspectReply)>>();
        private readonly LinkedList<(string key, SuspectReply reply)> _order = new LinkedList<(string, SuspectReply)>();

        public ReplyCache(int capacity = 200)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            _capacity = capacity;
        }

        public int Count => _map.Count;

        public static string Key(SuspectAsk ask)
        {
            var mask = string.Join(",", ask.Revealable.Select(f => f.Id).OrderBy(id => id, StringComparer.Ordinal));
            return $"{ask.CaseId}|{ask.Variant}|{ask.SuspectId}|{ask.Lang}|{mask}|{TextNormalizer.Normalize(ask.Line)}";
        }

        public bool TryGet(SuspectAsk ask, out SuspectReply reply)
        {
            if (_map.TryGetValue(Key(ask), out var node))
            {
                _order.Remove(node);
                _order.AddFirst(node);
                reply = node.Value.reply;
                return true;
            }
            reply = new SuspectReply();
            return false;
        }

        public void Put(SuspectAsk ask, SuspectReply reply)
        {
            var key = Key(ask);
            if (_map.TryGetValue(key, out var existing)) _order.Remove(existing);
            var node = _order.AddFirst((key, reply));
            _map[key] = node;
            while (_map.Count > _capacity)
            {
                var last = _order.Last!;
                _order.RemoveLast();
                _map.Remove(last.Value.key);
            }
        }
    }
}
