#nullable enable
using System;

namespace Fogbound.Core
{
    /// <summary>
    /// Live-AI call cap per app session (Design Bible §6, Steam's live-AI cost rule): <c>cap</c> from Remote Config
    /// (<c>interrogation_cap</c>; 0 = unlimited) plus <c>bonusPerPack</c> for every owned pack/DLC. Suggested questions
    /// and the local intent matcher never count.
    /// </summary>
    public static class InterrogationBudget
    {
        public static int Limit(int cap, int bonusPerPack, int ownedPacks) =>
            cap <= 0 ? int.MaxValue : cap + Math.Max(0, bonusPerPack) * Math.Max(0, ownedPacks);

        public static int Remaining(int cap, int bonusPerPack, int ownedPacks, int usedThisSession)
        {
            var limit = Limit(cap, bonusPerPack, ownedPacks);
            return limit == int.MaxValue ? int.MaxValue : Math.Max(0, limit - Math.Max(0, usedThisSession));
        }

        public static bool Unlimited(int cap) => cap <= 0;
    }
}
