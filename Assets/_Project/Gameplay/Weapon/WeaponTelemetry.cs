using System;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Snapshot of the five behavioral counters that drive weapon
    /// evolution. Mirrors <see cref="TelemetryState"/> field-for-field but
    /// is local to this module so the resolver isn't coupled to Data's
    /// representation (e.g. widening from <c>int</c> to <c>long</c> if the
    /// runtime store ever shifts).
    ///
    /// All counters are non-negative cumulative tallies. Pure data — no
    /// timestamps, no decay, no thresholds. The resolver only cares about
    /// the *relative* magnitudes at the moment of evaluation, never about
    /// progress over time, so this struct deliberately has no notion of
    /// "session" or "delta".
    /// </summary>
    [Serializable]
    public readonly struct WeaponTelemetry : IEquatable<WeaponTelemetry>
    {
        public readonly long DamageDealt;
        public readonly long DamageTaken;
        public readonly long MagicDealt;
        public readonly long Parries;
        public readonly long DashCount;

        public WeaponTelemetry(
            long damageDealt,
            long damageTaken,
            long magicDealt,
            long parries,
            long dashCount)
        {
            if (damageDealt < 0L) throw new ArgumentOutOfRangeException(nameof(damageDealt), "must be non-negative");
            if (damageTaken < 0L) throw new ArgumentOutOfRangeException(nameof(damageTaken), "must be non-negative");
            if (magicDealt  < 0L) throw new ArgumentOutOfRangeException(nameof(magicDealt),  "must be non-negative");
            if (parries     < 0L) throw new ArgumentOutOfRangeException(nameof(parries),     "must be non-negative");
            if (dashCount   < 0L) throw new ArgumentOutOfRangeException(nameof(dashCount),   "must be non-negative");

            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            MagicDealt  = magicDealt;
            Parries     = parries;
            DashCount   = dashCount;
        }

        public static readonly WeaponTelemetry Empty = default;

        /// <summary>Widening adapter from the Data runtime state.</summary>
        public static WeaponTelemetry FromState(TelemetryState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return new WeaponTelemetry(
                state.DamageDealt,
                state.DamageTaken,
                state.MagicDealt,
                state.Parries,
                state.DashCount);
        }

        public long Total => DamageDealt + DamageTaken + MagicDealt + Parries + DashCount;

        public bool Equals(WeaponTelemetry other)
            => DamageDealt == other.DamageDealt &&
               DamageTaken == other.DamageTaken &&
               MagicDealt  == other.MagicDealt  &&
               Parries     == other.Parries     &&
               DashCount   == other.DashCount;

        public override bool Equals(object obj) => obj is WeaponTelemetry o && Equals(o);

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
            => "WTel(dD=" + DamageDealt + ", dT=" + DamageTaken +
               ", mD=" + MagicDealt + ", par=" + Parries +
               ", dash=" + DashCount + ")";
    }
}
