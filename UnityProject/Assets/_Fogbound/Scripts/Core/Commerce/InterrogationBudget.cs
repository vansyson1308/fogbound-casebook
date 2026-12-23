#nullable enable
using System;

namespace Fogbound.Core
{
    /// <summary>
    /// Live-AI questions per app session (Remote Config <c>interrogation_cap</c>), plus <c>bonusPerPack</c> for every
    /// verified pack. Zero means none: the switch is off. There is no "unlimited" value, and a cap above
    /// <see cref="Ceiling"/> is cut to it. The server enforces its own ceilings, which a restart cannot reset.
    /// Suggested questions and the on-device matcher never count.
    /// </summary>
    public static class InterrogationBudget
    {
        public const int Ceiling = 300;

        public static int Limit(int cap, int bonusPerPack, int ownedPacks)
        {
            if (cap <= 0) return 0;
            var total = (long)cap + (long)Math.Max(0, bonusPerPack) * Math.Max(0, ownedPacks);
            return (int)Math.Min(Ceiling, total);
        }

        public static int Remaining(int cap, int bonusPerPack, int ownedPacks, int usedThisSession) =>
            Math.Max(0, Limit(cap, bonusPerPack, ownedPacks) - Math.Max(0, usedThisSession));
    }
}
