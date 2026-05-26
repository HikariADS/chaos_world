using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Output shadow of the world state at run completion. Carries the
    /// seed (so the run can be identified), the total ticks elapsed,
    /// and how many chunks the player ended up modifying.
    ///
    /// Distinct from <see cref="WorldDelta"/>: <c>WorldDelta</c> is the
    /// input projection, <c>WorldSnapshot</c> is the immutable output
    /// embedded in <see cref="RunSummary"/>. Today they happen to share
    /// the same fields; keeping them as separate types lets the input
    /// projection grow (e.g., add structure counts) without forcing the
    /// output schema to change.
    /// </summary>
    [Serializable]
    public readonly struct WorldSnapshot : IEquatable<WorldSnapshot>
    {
        public readonly int  Seed;
        public readonly long TicksElapsed;
        public readonly int  ModifiedChunkCount;

        public WorldSnapshot(int seed, long ticksElapsed, int modifiedChunkCount)
        {
            if (ticksElapsed       < 0L) throw new ArgumentOutOfRangeException(nameof(ticksElapsed),       "must be non-negative");
            if (modifiedChunkCount < 0)  throw new ArgumentOutOfRangeException(nameof(modifiedChunkCount), "must be non-negative");

            Seed               = seed;
            TicksElapsed       = ticksElapsed;
            ModifiedChunkCount = modifiedChunkCount;
        }

        public static readonly WorldSnapshot Empty = default;

        public static WorldSnapshot FromDelta(in WorldDelta delta)
            => new WorldSnapshot(delta.Seed, delta.TicksElapsed, delta.ModifiedChunkCount);

        public bool Equals(WorldSnapshot other)
            => Seed               == other.Seed &&
               TicksElapsed       == other.TicksElapsed &&
               ModifiedChunkCount == other.ModifiedChunkCount;

        public override bool Equals(object obj) => obj is WorldSnapshot s && Equals(s);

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
            => "WorldSnapshot(seed=" + Seed + ", ticks=" + TicksElapsed +
               ", modChunks=" + ModifiedChunkCount + ")";
    }
}
