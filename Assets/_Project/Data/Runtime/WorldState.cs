using System;
using System.Collections.Generic;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// World runtime state: seed, current world time, the set of chunks the
    /// player has modified (the persistent world delta), and aggregated
    /// ecology counters.
    ///
    /// <see cref="ModifiedChunks"/> is intentionally a delta, not a streaming
    /// list of currently-loaded chunks. Chunk streaming is a presentation /
    /// gameplay concern and lives outside the data model. Schema versioning
    /// lives in the Save module.
    /// </summary>
    [Serializable]
    public sealed class WorldState
    {
        public int                   Seed           { get; }
        public long                  TimeTicks      { get; }
        public IReadOnlyList<ChunkKey> ModifiedChunks { get; }
        public WorldEcologyState     Ecology        { get; }

        public WorldState(
            int                    seed           = 0,
            long                   timeTicks      = 0L,
            IReadOnlyList<ChunkKey> modifiedChunks = null,
            WorldEcologyState      ecology        = null)
        {
            Seed           = seed;
            TimeTicks      = timeTicks;
            ModifiedChunks = modifiedChunks ?? Array.Empty<ChunkKey>();
            Ecology        = ecology        ?? WorldEcologyState.Empty;
        }

        public TimeSpan Time => TimeSpan.FromTicks(TimeTicks);

        public static readonly WorldState Empty = new WorldState();

        public WorldState With(
            int?                   seed           = null,
            long?                  timeTicks      = null,
            IReadOnlyList<ChunkKey> modifiedChunks = null,
            WorldEcologyState      ecology        = null)
            => new WorldState(
                seed           ?? Seed,
                timeTicks      ?? TimeTicks,
                modifiedChunks ?? ModifiedChunks,
                ecology        ?? Ecology);

        public override string ToString()
            => "World(seed=" + Seed + ", time=" + Time + ", modifiedChunks=" +
               ModifiedChunks.Count + ", " + Ecology + ")";
    }
}
