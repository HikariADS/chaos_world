using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Input shadow describing the persistent world delta at the moment
    /// the ending fires. Derived by Bootstrap from <c>Data.WorldState</c>
    /// (allowed) and the live World runtime (sibling — not allowed for
    /// Ending, so Bootstrap projects).
    /// </summary>
    [Serializable]
    public readonly struct WorldDelta : IEquatable<WorldDelta>
    {
        public readonly int  Seed;
        public readonly long TicksElapsed;
        public readonly int  ModifiedChunkCount;

        public WorldDelta(int seed, long ticksElapsed, int modifiedChunkCount)
        {
            if (ticksElapsed       < 0L) throw new ArgumentOutOfRangeException(nameof(ticksElapsed),       "must be non-negative");
            if (modifiedChunkCount < 0)  throw new ArgumentOutOfRangeException(nameof(modifiedChunkCount), "must be non-negative");

            Seed               = seed;
            TicksElapsed       = ticksElapsed;
            ModifiedChunkCount = modifiedChunkCount;
        }

        public static readonly WorldDelta Empty = default;

        public bool Equals(WorldDelta other)
            => Seed               == other.Seed &&
               TicksElapsed       == other.TicksElapsed &&
               ModifiedChunkCount == other.ModifiedChunkCount;

        public override bool Equals(object obj) => obj is WorldDelta d && Equals(d);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Seed;
                h = (h * 397) ^ TicksElapsed.GetHashCode();
                h = (h * 397) ^ ModifiedChunkCount;
                return h;
            }
        }

        public override string ToString()
            => "WorldDelta(seed=" + Seed + ", ticks=" + TicksElapsed +
               ", modChunks=" + ModifiedChunkCount + ")";
    }
}
