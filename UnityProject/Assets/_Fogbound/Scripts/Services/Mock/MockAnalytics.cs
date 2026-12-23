#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Fogbound.Services
{
    public sealed record AnalyticsRecord(DateTime TimeUtc, string Name, IReadOnlyDictionary<string, object> Props, bool IsMilestone);

    /// <summary>Logs every event to the console and keeps the last <see cref="Capacity"/> in a ring buffer (tests, debug overlay).</summary>
    public sealed class MockAnalytics : IAnalytics
    {
        public const int Capacity = 256;

        private readonly Queue<AnalyticsRecord> _recent = new Queue<AnalyticsRecord>();
        private readonly bool _log;

        public MockAnalytics(bool logToConsole = true)
        {
            _log = logToConsole;
        }

        public IReadOnlyList<AnalyticsRecord> Recent => _recent.ToArray();

        public void Event(string name, IDictionary<string, object>? props = null) => Record(name, props, false);

        public void Milestone(string name) => Record(name, null, true);

        /// <summary>Local ring only: kept for the debug overlay regardless of consent (nothing leaves the device).</summary>
        public bool Consent { get; private set; } = true;

        /// <summary>Tests set it to walk through the first-launch question.</summary>
        public bool AsksConsent { get; set; }

        public void SetConsent(bool granted) => Consent = granted;

        public System.Threading.Tasks.Task RequestDataDeletion()
        {
            _recent.Clear();
            return System.Threading.Tasks.Task.CompletedTask;
        }

        private void Record(string name, IDictionary<string, object>? props, bool milestone)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("Event name is required.", nameof(name));
            var copy = props == null ? new Dictionary<string, object>() : new Dictionary<string, object>(props);
            _recent.Enqueue(new AnalyticsRecord(DateTime.UtcNow, name, copy, milestone));
            while (_recent.Count > Capacity) _recent.Dequeue();
            if (_log)
                Debug.Log($"[analytics] {(milestone ? "milestone " : "")}{name} {string.Join(" ", copy.Select(kv => kv.Key + "=" + kv.Value))}");
        }
    }
}
