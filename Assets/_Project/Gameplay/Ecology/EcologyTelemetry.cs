using System;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// Immutable aggregate snapshot of the four ecology counters. Same
    /// shape as <see cref="WorldEcologyState"/> but typed as
    /// <see cref="long"/> so accumulated cross-session totals can survive
    /// the playthrough of a very dedicated player without overflowing.
    ///
    /// Per-id (per-monster, per-ore, …) breakdowns are NOT stored here —
    /// they live inside <see cref="EcologyRuntime"/> as live dictionaries
    /// and are exposed read-only via <see cref="EcologySnapshot"/>.
    /// This struct is the cross-module / cross-save shape; it deliberately
    /// matches <see cref="WorldEcologyState"/> field-for-field.
    /// </summary>
    [Serializable]
    public readonly struct EcologyTelemetry : IEquatable<EcologyTelemetry>
    {
        public readonly long KillCount;
        public readonly long ResourceMined;
        public readonly long NpcKilled;
        public readonly long BlocksPlaced;

        public EcologyTelemetry(
            long killCount     = 0L,
            long resourceMined = 0L,
            long npcKilled     = 0L,
            long blocksPlaced  = 0L)
        {
            if (killCount     < 0L) throw new ArgumentOutOfRangeException(nameof(killCount),     "must be non-negative");
            if (resourceMined < 0L) throw new ArgumentOutOfRangeException(nameof(resourceMined), "must be non-negative");
            if (npcKilled     < 0L) throw new ArgumentOutOfRangeException(nameof(npcKilled),     "must be non-negative");
            if (blocksPlaced  < 0L) throw new ArgumentOutOfRangeException(nameof(blocksPlaced),  "must be non-negative");

            KillCount     = killCount;
            ResourceMined = resourceMined;
            NpcKilled     = npcKilled;
            BlocksPlaced  = blocksPlaced;
        }

        public static readonly EcologyTelemetry Empty = default;

        public bool IsEmpty => KillCount == 0L && ResourceMined == 0L && NpcKilled == 0L && BlocksPlaced == 0L;

        public long Total => KillCount + ResourceMined + NpcKilled + BlocksPlaced;

        public long Get(EcologyKind kind)
        {
            switch (kind)
            {
                case EcologyKind.MonsterKilled: return KillCount;
                case EcologyKind.ResourceMined: return ResourceMined;
                case EcologyKind.NpcKilled:     return NpcKilled;
                case EcologyKind.BlocksPlaced:  return BlocksPlaced;
                default:                        throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>
        /// Return a new telemetry with <paramref name="amount"/> added to
        /// the counter identified by <paramref name="kind"/>. Negative
        /// amounts are rejected — the world only remembers, it never
        /// forgets ("no recovery").
        /// </summary>
        public EcologyTelemetry Add(EcologyKind kind, long amount)
        {
            if (amount < 0L) throw new ArgumentOutOfRangeException(nameof(amount), "ecology counters only grow; recovery is disabled");
            if (amount == 0L) return this;
            switch (kind)
            {
                case EcologyKind.MonsterKilled: return new EcologyTelemetry(KillCount + amount, ResourceMined, NpcKilled, BlocksPlaced);
                case EcologyKind.ResourceMined: return new EcologyTelemetry(KillCount, ResourceMined + amount, NpcKilled, BlocksPlaced);
                case EcologyKind.NpcKilled:     return new EcologyTelemetry(KillCount, ResourceMined, NpcKilled + amount, BlocksPlaced);
                case EcologyKind.BlocksPlaced:  return new EcologyTelemetry(KillCount, ResourceMined, NpcKilled, BlocksPlaced + amount);
                default:                        throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>
        /// Adapter from the persistence DTO. Ecology references
        /// <see cref="Data.Runtime"/> read-only — this is the only ingress
        /// for cross-session ecology aggregates. The conversion widens
        /// <see cref="int"/> → <see cref="long"/> because runtime tracking
        /// accumulates faster than persisted snapshots.
        /// </summary>
        public static EcologyTelemetry FromState(WorldEcologyState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            return new EcologyTelemetry(
                killCount:     state.KillCount,
                resourceMined: state.ResourceMined,
                npcKilled:     state.NpcKilled,
                blocksPlaced:  state.BlocksPlaced);
        }

        public bool Equals(EcologyTelemetry other)
            => KillCount     == other.KillCount &&
               ResourceMined == other.ResourceMined &&
               NpcKilled     == other.NpcKilled &&
               BlocksPlaced  == other.BlocksPlaced;

        public override bool Equals(object obj) => obj is EcologyTelemetry o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = KillCount.GetHashCode();
                h = (h * 397) ^ ResourceMined.GetHashCode();
                h = (h * 397) ^ NpcKilled.GetHashCode();
                h = (h * 397) ^ BlocksPlaced.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "Telemetry(kills=" + KillCount + ", mined=" + ResourceMined +
               ", npcs=" + NpcKilled + ", placed=" + BlocksPlaced + ")";
    }
}
