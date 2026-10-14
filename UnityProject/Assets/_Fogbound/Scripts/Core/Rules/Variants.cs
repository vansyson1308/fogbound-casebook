#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Fogbound.Core
{
    /// <summary>Stable variant assignment (GDD §8.9). Never change the hash: saves and shares depend on it.</summary>
    public static class Variants
    {
        private const uint FnvOffset = 2166136261;
        private const uint FnvPrime = 16777619;

        /// <summary>32-bit FNV-1a over the UTF-8 bytes of <paramref name="text"/>.</summary>
        public static uint Fnv1a(string text)
        {
            var hash = FnvOffset;
            foreach (var b in Encoding.UTF8.GetBytes(text))
            {
                hash ^= b;
                hash *= FnvPrime;
            }
            return hash;
        }

        /// <summary>The variant a player gets for a story case: FNV-1a("playerId:caseId") mod n.</summary>
        public static VariantData Assign(string playerId, string caseId, IReadOnlyList<VariantData> variants)
        {
            if (variants.Count == 0) throw new ArgumentException("Case has no variants.", nameof(variants));
            return variants[(int)(Fnv1a(playerId + ":" + caseId) % (uint)variants.Count)];
        }

        /// <summary>Index of today's variant for a daily mini — identical for every player: FNV-1a("yyyy-MM-dd:miniId") mod n.</summary>
        public static int Daily(DateTime dateUtc, string miniId, int n)
        {
            if (n <= 0) throw new ArgumentOutOfRangeException(nameof(n), "Need at least one variant.");
            var key = dateUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ":" + miniId;
            return (int)(Fnv1a(key) % (uint)n);
        }
    }
}
