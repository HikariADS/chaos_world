using System;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Pure (no state, no I/O, no time) helpers translating affinity
    /// and ecology pressure into integer outcomes:
    ///
    ///   • <see cref="PriceForVisitorBuys"/> — applies the spec formula
    ///     <c>basePrice × (200 − affinity) / 100</c>.
    ///   • <see cref="PriceForVisitorSells"/> — applies the natural
    ///     inverse <c>basePrice × 100 / (200 − affinity)</c>; the
    ///     spec gave only the buy side, so the design note in
    ///     ARCHITECTURE §15 explains the choice.
    ///   • <see cref="OfferCountFor"/> — linear scaling
    ///     <c>maxCount × (100 + affinity) / 200</c>: friendly NPCs offer
    ///     more, hostile NPCs offer none.
    ///   • <see cref="SpawnChancePercent"/> — base × affinity factor
    ///     minus ecology kill penalty, clamped to <c>[0, 100]</c>.
    ///
    /// All math is deterministic integer math. No <see cref="System.Random"/>;
    /// the dice roll for "should I spawn?" is Bootstrap's responsibility.
    /// </summary>
    public sealed class NpcResolver
    {
        /// <summary>Price the visitor pays the NPC for a <see cref="OfferKind.Sell"/> offer.</summary>
        public int PriceForVisitorBuys(int basePrice, NpcAffinity affinity)
        {
            if (basePrice < 0) throw new ArgumentOutOfRangeException(nameof(basePrice), "basePrice must be non-negative");
            return basePrice * affinity.PriceMultiplierPercent / 100;
        }

        /// <summary>Price the NPC pays the visitor for a <see cref="OfferKind.Buy"/> offer (natural inverse of the buy formula).</summary>
        public int PriceForVisitorSells(int basePrice, NpcAffinity affinity)
        {
            if (basePrice < 0) throw new ArgumentOutOfRangeException(nameof(basePrice), "basePrice must be non-negative");
            int mult = affinity.PriceMultiplierPercent; // 100..300, never zero
            return basePrice * 100 / mult;
        }

        /// <summary>How many uses of an offer the NPC actually exposes, scaled by affinity.</summary>
        public int OfferCountFor(int maxCount, NpcAffinity affinity)
        {
            if (maxCount < 0) throw new ArgumentOutOfRangeException(nameof(maxCount), "maxCount must be non-negative");
            int scaled = maxCount * (100 + affinity.Value) / 200;
            if (scaled < 0) scaled = 0;
            if (scaled > maxCount) scaled = maxCount; // safety; can't exceed the authored cap
            return scaled;
        }

        /// <summary>
        /// Probability (percent, integer-clamped to <c>[0, 100]</c>) that the NPC
        /// appears for a given visitor under current ecology pressure.
        /// Bootstrap rolls the actual dice.
        /// </summary>
        public int SpawnChancePercent(in NpcSpawnRule rule, NpcAffinity visitorAffinity, long npcKilledCount)
        {
            if (npcKilledCount < 0) throw new ArgumentOutOfRangeException(nameof(npcKilledCount), "npcKilledCount must be non-negative");

            // 1) base × affinity factor; range [0, base].
            long afterAffinity = (long)rule.BaseSpawnChancePercent * (100 + visitorAffinity.Value) / 200;

            // 2) ecology penalty: kills above the threshold reduce chance.
            long overKills = npcKilledCount > rule.KillsBeforePenalty
                ? npcKilledCount - rule.KillsBeforePenalty
                : 0L;
            long penalty   = overKills * rule.PenaltyPerKillPercent;

            long raw = afterAffinity - penalty;
            if (raw < 0L)   raw = 0L;
            if (raw > 100L) raw = 100L;
            return (int)raw;
        }
    }
}
