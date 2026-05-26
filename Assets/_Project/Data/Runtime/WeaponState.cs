using System;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// Per-weapon runtime state: which base weapon, its tier, its evolution
    /// branch, and per-weapon telemetry. No reference to UnityEngine.Object.
    /// Schema versioning lives in the Save module.
    /// </summary>
    [Serializable]
    public sealed class WeaponState
    {
        public string          BaseId      { get; }
        public int             Tier        { get; }
        public string          EvolutionId { get; }
        public TelemetryState  Telemetry   { get; }

        public WeaponState(
            string          baseId       = null,
            int             tier         = 0,
            string          evolutionId  = null,
            TelemetryState  telemetry    = null)
        {
            BaseId      = baseId      ?? string.Empty;
            Tier        = tier;
            EvolutionId = evolutionId ?? string.Empty;
            Telemetry   = telemetry   ?? TelemetryState.Empty;
        }

        public static readonly WeaponState Empty = new WeaponState();

        public WeaponState With(
            string          baseId      = null,
            int?            tier        = null,
            string          evolutionId = null,
            TelemetryState  telemetry   = null)
            => new WeaponState(
                baseId      ?? BaseId,
                tier        ?? Tier,
                evolutionId ?? EvolutionId,
                telemetry   ?? Telemetry);

        public override string ToString()
            => "Weapon(base=" + BaseId + ", tier=" + Tier +
               ", evolution=" + (string.IsNullOrEmpty(EvolutionId) ? "(none)" : EvolutionId) +
               ", " + Telemetry + ")";
    }
}
