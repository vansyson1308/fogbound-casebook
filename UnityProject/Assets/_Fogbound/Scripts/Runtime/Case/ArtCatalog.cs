using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Sprites by asset id (file name without extension), as named in case JSON ("ev_c01_cup", "char_c01_lottie_nervous").
    /// Built by Fogbound/Art/Build Art Catalog. DECISION: one in-build catalog for Chapter 1; packs move to Addressables in M4.
    /// </summary>
    [CreateAssetMenu(menuName = "Fogbound/Art Catalog", fileName = "ArtCatalog")]
    public sealed class ArtCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string id;
            public Sprite sprite;
        }

        public List<Entry> entries = new List<Entry>();

        private Dictionary<string, Sprite> _map;
        private readonly Dictionary<string, Sprite> _packs = new Dictionary<string, Sprite>();

        /// <summary>Sprites loaded from an installed content pack (Addressables); looked up after the built-in ones.</summary>
        public void Register(IEnumerable<Sprite> sprites)
        {
            foreach (var s in sprites)
                if (s != null) _packs[s.name] = s;
        }

        public Sprite Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_map == null)
            {
                _map = new Dictionary<string, Sprite>();
                foreach (var e in entries)
                    if (!string.IsNullOrEmpty(e.id) && e.sprite != null) _map[e.id] = e.sprite;
            }
            return _map.TryGetValue(id, out var s) ? s : _packs.TryGetValue(id, out var p) ? p : null;
        }

        /// <summary>Small (256-px) evidence icon when one exists, else the full image.</summary>
        public Sprite Icon(string id) => Get(id + "_256") ?? Get(id);

        /// <summary>Portrait for a suspect asset base ("char_c01_lottie") and mood; falls back to neutral.</summary>
        public Sprite Portrait(string baseId, string mood) => Get($"{baseId}_{mood}") ?? Get($"{baseId}_neutral");

        private void OnValidate() => _map = null;
    }
}
