using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// Defensive read-only view of the ecology runtime at a moment in
    /// time. The runtime's per-id dictionaries are deep-copied on
    /// snapshot so consumers can inspect the world without races and
    /// without keeping live references into the runtime's internal state.
    ///
    /// Snapshots are immutable from the outside (the
    /// <see cref="IReadOnlyDictionary{TKey,TValue}"/> views wrap
    /// internal arrays); call <see cref="EcologyRuntime.Snapshot"/>
    /// whenever a fresh picture is needed.
    /// </summary>
    [Serializable]
    public readonly struct EcologySnapshot
    {
        /// <summary>Aggregate (sum-across-ids) counters at snapshot time.</summary>
        public readonly EcologyTelemetry Aggregate;

        public readonly IReadOnlyDictionary<string, long> MonsterKills;
        public readonly IReadOnlyDictionary<string, long> ResourceMined;
        public readonly IReadOnlyDictionary<string, long> NpcKills;
        public readonly IReadOnlyDictionary<string, long> BlocksPlaced;

        public readonly long TimestampTicks;

        public EcologySnapshot(
            in EcologyTelemetry             aggregate,
            IReadOnlyDictionary<string, long> monsterKills,
            IReadOnlyDictionary<string, long> resourceMined,
            IReadOnlyDictionary<string, long> npcKills,
            IReadOnlyDictionary<string, long> blocksPlaced,
            long                              timestampTicks)
        {
            Aggregate      = aggregate;
            MonsterKills   = monsterKills  ?? throw new ArgumentNullException(nameof(monsterKills));
            ResourceMined  = resourceMined ?? throw new ArgumentNullException(nameof(resourceMined));
            NpcKills       = npcKills      ?? throw new ArgumentNullException(nameof(npcKills));
            BlocksPlaced   = blocksPlaced  ?? throw new ArgumentNullException(nameof(blocksPlaced));
            TimestampTicks = timestampTicks;
        }

        /// <summary>
        /// Per-kind dictionary lookup. The returned map is the same
        /// reference stored on the snapshot — caller treats it as
        /// read-only.
        /// </summary>
        public IReadOnlyDictionary<string, long> ByKind(EcologyKind kind)
        {
            switch (kind)
            {
                case EcologyKind.MonsterKilled: return MonsterKills;
                case EcologyKind.ResourceMined: return ResourceMined;
                case EcologyKind.NpcKilled:     return NpcKills;
                case EcologyKind.BlocksPlaced:  return BlocksPlaced;
                default:                        throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>Per-id lookup with a "zero on miss" convenience.</summary>
        public long Get(EcologyKind kind, string id)
        {
            if (string.IsNullOrEmpty(id)) return 0L;
            var map = ByKind(kind);
            return map.TryGetValue(id, out var v) ? v : 0L;
        }

        public override string ToString()
            => "Snapshot(t=" + TimestampTicks + ", " + Aggregate + ", ids: " +
               MonsterKills.Count + "m / " + ResourceMined.Count + "o / " +
               NpcKills.Count + "n / " + BlocksPlaced.Count + "b)";
    }
}
