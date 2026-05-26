using System;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// Counters for combat actions. Pure data, no behavior.
    /// Update via <see cref="With"/>; no in-place mutation.
    /// Schema versioning is owned by the Save module, not by runtime state.
    /// </summary>
    [Serializable]
    public sealed class TelemetryState
    {
        public int DamageDealt { get; }
        public int DamageTaken { get; }
        public int MagicDealt  { get; }
        public int Parries     { get; }
        public int DashCount   { get; }

        public TelemetryState(
            int damageDealt = 0,
            int damageTaken = 0,
            int magicDealt  = 0,
            int parries     = 0,
            int dashCount   = 0)
        {
            DamageDealt = damageDealt;
            DamageTaken = damageTaken;
            MagicDealt  = magicDealt;
            Parries     = parries;
            DashCount   = dashCount;
        }

        public static readonly TelemetryState Empty = new TelemetryState();

        public TelemetryState With(
            int? damageDealt = null,
            int? damageTaken = null,
            int? magicDealt  = null,
            int? parries     = null,
            int? dashCount   = null)
            => new TelemetryState(
                damageDealt ?? DamageDealt,
                damageTaken ?? DamageTaken,
                magicDealt  ?? MagicDealt,
                parries     ?? Parries,
                dashCount   ?? DashCount);

        public override string ToString()
            => "Telemetry(dmgOut=" + DamageDealt + ", dmgIn=" + DamageTaken +
               ", magic=" + MagicDealt + ", parries=" + Parries +
               ", dashes=" + DashCount + ")";
    }
}
