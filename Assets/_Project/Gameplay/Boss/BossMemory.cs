using System;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Snapshot of the five behavioral counters a previous run produced —
    /// the same set of counters <see cref="TelemetryState"/> tracks and
    /// the Weapon module already consumes. Boss reads this snapshot to
    /// shape the *final boss* (phase tuning, weapon-profile reward,
    /// scoring); it never persists or mutates it, so there is no save
    /// coupling.
    ///
    /// Stored as <see cref="long"/> so multi-run accumulations don't
    /// overflow (<see cref="TelemetryState"/>'s ints stay
    /// authoritative — this is a Boss-local widening adapter).
    /// </summary>
    [Serializable]
    public readonly struct BossMemory : IEquatable<BossMemory>
    {
        public readonly long DamageDealt;
        public readonly long DamageTaken;
        public readonly long MagicDealt;
        public readonly long Parries;
        public readonly long DashCount;

        public BossMemory(
            long damageDealt = 0L,
            long damageTaken = 0L,
            long magicDealt  = 0L,
            long parries     = 0L,
            long dashCount   = 0L)
        {
            if (damageDealt < 0L) throw new ArgumentOutOfRangeException(nameof(damageDealt));
            if (damageTaken < 0L) throw new ArgumentOutOfRangeException(nameof(damageTaken));
            if (magicDealt  < 0L) throw new ArgumentOutOfRangeException(nameof(magicDealt));
            if (parries     < 0L) throw new ArgumentOutOfRangeException(nameof(parries));
            if (dashCount   < 0L) throw new ArgumentOutOfRangeException(nameof(dashCount));

            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            MagicDealt  = magicDealt;
            Parries     = parries;
            DashCount   = dashCount;
        }

        public static readonly BossMemory Empty = default;

        public bool IsEmpty
            => DamageDealt == 0L &&
               DamageTaken == 0L &&
               MagicDealt  == 0L &&
               Parries     == 0L &&
               DashCount   == 0L;

        public long Total
            => DamageDealt + DamageTaken + MagicDealt + Parries + DashCount;

        /// <summary>
        /// Adapt a runtime <see cref="TelemetryState"/> into a
        /// Boss-local memory snapshot. The two types are deliberately
        /// distinct: Boss cannot share a type with Weapon (sibling rule)
        /// even though both read the same five counters.
        /// </summary>
        public static BossMemory FromState(TelemetryState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return new BossMemory(
                damageDealt: state.DamageDealt,
                damageTaken: state.DamageTaken,
                magicDealt:  state.MagicDealt,
                parries:     state.Parries,
                dashCount:   state.DashCount);
        }

        /// <summary>
        /// Distill the raw five counters into a normalized
        /// <see cref="BossAdaptation"/>. The mapping is the obvious
        /// 1:1 (DamageDealt→Aggression, DamageTaken→Defense,
        /// MagicDealt→Magic, Parries→Counter, DashCount→Mobility),
        /// followed by integer normalization to a total of 100.
        ///
        /// Algorithm (Largest Remainder Method, fully deterministic):
        ///   1. If <see cref="Total"/> is zero, return
        ///      <see cref="BossAdaptation.Neutral"/>. No play history
        ///      means no preferred axis.
        ///   2. Compute <c>floor[i] = counter[i] * 100 / Total</c> for
        ///      each of the five counters (integer truncation). Sum
        ///      will be 96–100; the gap is the "residual".
        ///   3. Hand out one residual point at a time to whichever
        ///      counter has the largest fractional remainder
        ///      (<c>counter[i]·100 − floor[i]·Total</c>). Ties are
        ///      broken by field order — Aggression > Defense > Magic >
        ///      Counter > Mobility — so the same input always produces
        ///      the same output across platforms.
        ///
        /// The resulting struct's five fields sum to exactly 100 for any
        /// non-empty memory.
        /// </summary>
        public BossAdaptation Normalize()
        {
            long total = Total;
            if (total == 0L) return BossAdaptation.Neutral;

            // Five counters in field order: Aggression, Defense, Magic, Counter, Mobility.
            long[] raw     = { DamageDealt, DamageTaken, MagicDealt, Parries, DashCount };
            int[]  shares  = new int[5];
            long[] remain  = new long[5];
            int    handed  = 0;

            for (int i = 0; i < 5; i++)
            {
                long scaled = raw[i] * 100L;
                shares[i]   = (int)(scaled / total);
                remain[i]   = scaled - (long)shares[i] * total;
                handed     += shares[i];
            }

            int residual = 100 - handed;

            // Largest-Remainder distribution. residual is in [0..4]; we
            // award one point per iteration and disqualify the winner so
            // it cannot win twice. Iteration goes Aggression → Mobility
            // (field order) so equal-remainder ties go to the earlier
            // axis deterministically.
            while (residual > 0)
            {
                int  bestIdx = 0;
                long bestRem = remain[0];
                for (int i = 1; i < 5; i++)
                {
                    if (remain[i] > bestRem)
                    {
                        bestIdx = i;
                        bestRem = remain[i];
                    }
                }
                shares[bestIdx]++;
                remain[bestIdx] = -1L;   // disqualify
                residual--;
            }

            return new BossAdaptation(
                aggression: shares[0],
                defense:    shares[1],
                magic:      shares[2],
                counter:    shares[3],
                mobility:   shares[4]);
        }

        public bool Equals(BossMemory other)
            => DamageDealt == other.DamageDealt &&
               DamageTaken == other.DamageTaken &&
               MagicDealt  == other.MagicDealt  &&
               Parries     == other.Parries     &&
               DashCount   == other.DashCount;

        public override bool Equals(object obj) => obj is BossMemory o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = DamageDealt.GetHashCode();
                h = (h * 397) ^ DamageTaken.GetHashCode();
                h = (h * 397) ^ MagicDealt .GetHashCode();
                h = (h * 397) ^ Parries    .GetHashCode();
                h = (h * 397) ^ DashCount  .GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "BossMemory(dmgOut=" + DamageDealt +
               ", dmgIn=" + DamageTaken +
               ", magic=" + MagicDealt +
               ", parries=" + Parries +
               ", dashes=" + DashCount + ")";
    }
}
