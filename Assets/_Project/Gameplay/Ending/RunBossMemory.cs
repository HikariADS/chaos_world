using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Local shadow of <c>Boss.BossMemory</c>: cumulative encounter
    /// counters widened to <see cref="long"/> so multi-encounter totals
    /// don't risk overflow.
    ///
    /// Lives here for the same reason as <see cref="RunBossAdaptation"/>:
    /// Bootstrap projects <c>Boss.BossMemory → RunBossMemory</c> at the
    /// sibling boundary.
    /// </summary>
    [Serializable]
    public readonly struct RunBossMemory : IEquatable<RunBossMemory>
    {
        public readonly long DamageDealt;
        public readonly long DamageTaken;
        public readonly long MagicDealt;
        public readonly long Parries;
        public readonly long DashCount;

        public RunBossMemory(long damageDealt, long damageTaken, long magicDealt, long parries, long dashCount)
        {
            if (damageDealt < 0) throw new ArgumentOutOfRangeException(nameof(damageDealt), "must be non-negative");
            if (damageTaken < 0) throw new ArgumentOutOfRangeException(nameof(damageTaken), "must be non-negative");
            if (magicDealt  < 0) throw new ArgumentOutOfRangeException(nameof(magicDealt),  "must be non-negative");
            if (parries     < 0) throw new ArgumentOutOfRangeException(nameof(parries),     "must be non-negative");
            if (dashCount   < 0) throw new ArgumentOutOfRangeException(nameof(dashCount),   "must be non-negative");

            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            MagicDealt  = magicDealt;
            Parries     = parries;
            DashCount   = dashCount;
        }

        public static readonly RunBossMemory Empty = default;

        public long Total => DamageDealt + DamageTaken + MagicDealt + Parries + DashCount;
        public bool IsEmpty => Total == 0L;

        public bool Equals(RunBossMemory other)
            => DamageDealt == other.DamageDealt &&
               DamageTaken == other.DamageTaken &&
               MagicDealt  == other.MagicDealt  &&
               Parries     == other.Parries     &&
               DashCount   == other.DashCount;

        public override bool Equals(object obj) => obj is RunBossMemory m && Equals(m);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = DamageDealt.GetHashCode();
                h = (h * 397) ^ DamageTaken.GetHashCode();
                h = (h * 397) ^ MagicDealt.GetHashCode();
                h = (h * 397) ^ Parries.GetHashCode();
                h = (h * 397) ^ DashCount.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "BossMemory(dmgOut=" + DamageDealt + ", dmgIn=" + DamageTaken +
               ", magic=" + MagicDealt + ", parries=" + Parries +
               ", dashes=" + DashCount + ")";
    }
}
