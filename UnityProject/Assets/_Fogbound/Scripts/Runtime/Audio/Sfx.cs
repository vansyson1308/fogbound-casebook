using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fogbound.Runtime
{
    public enum SfxId { Paper, Card, Stamp, Teacup, Gasp }

    /// <summary>Plays catalog clips on one 2D AudioSource. Silent without a catalog (tests, headless).</summary>
    public sealed class Sfx
    {
        /// <summary>Same clip again within this window is dropped (several cards found at once = one slide).</summary>
        public const float RepeatWindow = 0.08f;

        private readonly SfxCatalog _catalog;
        private readonly AudioSource _source;
        private readonly Dictionary<SfxId, float> _lastPlayed = new Dictionary<SfxId, float>();
        private readonly List<SfxId> _history = new List<SfxId>();

        public Sfx(SfxCatalog catalog, AudioSource source)
        {
            _catalog = catalog;
            _source = source;
            if (_source != null)
            {
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
            }
        }

        public static Sfx Silent => new Sfx(null, null);

        /// <summary>Effects requested so far (most recent last) — lets PlayMode tests assert cues without audio.</summary>
        public IReadOnlyList<SfxId> History => _history;

        public event Action<SfxId> Played;

        public void Play(SfxId id, float volume = 1f)
        {
            var now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(id, out var last) && now - last < RepeatWindow) return;
            _lastPlayed[id] = now;
            _history.Add(id);
            if (_history.Count > 64) _history.RemoveAt(0);
            Played?.Invoke(id);
            var clip = _catalog != null ? _catalog.Clip(id) : null;
            if (clip != null && _source != null) _source.PlayOneShot(clip, volume);
        }
    }
}
