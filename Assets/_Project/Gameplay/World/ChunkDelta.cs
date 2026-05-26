using System;
using System.Collections.Generic;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// The set of cell changes applied to a chunk's pristine procedural state.
    /// Each entry is a <see cref="CellMutation"/> capturing the original
    /// pristine block, the current overridden block, and the timestamp of
    /// the latest write.
    ///
    /// The delta survives unload/load cycles inside the runtime; on re-load
    /// the manager regenerates the chunk from seed and replays every
    /// mutation's <see cref="CellMutation.NewBlock"/>.
    ///
    /// ChunkDelta is the runtime-side concept. The persistence-side concept
    /// is <c>ChaosWorld.Data.Runtime.WorldState.ModifiedChunks</c>; mapping
    /// between the two is the responsibility of whichever module eventually
    /// owns save integration (out of scope for World Runtime).
    /// </summary>
    public sealed class ChunkDelta
    {
        public ChunkKey Key { get; }

        private readonly Dictionary<int, CellMutation> _mutations = new Dictionary<int, CellMutation>();

        public ChunkDelta(ChunkKey key) { Key = key; }

        public int  MutationCount => _mutations.Count;
        public bool IsEmpty       => _mutations.Count == 0;

        /// <summary>
        /// Record a mutation of <paramref name="localX"/>/<paramref name="localY"/>
        /// from <paramref name="oldBlock"/> to <paramref name="newBlock"/> at
        /// <paramref name="timestamp"/>.
        ///
        /// Cumulative: if a mutation already exists for this cell, the original
        /// <see cref="CellMutation.OldBlock"/> is preserved (it is the pristine
        /// value at the moment of the first write); only
        /// <see cref="CellMutation.NewBlock"/> and <see cref="CellMutation.Timestamp"/>
        /// are updated.
        /// </summary>
        public void Set(int localX, int localY, Block oldBlock, Block newBlock, long timestamp)
        {
            EnsureInRange(localX, localY);
            var idx = localY * Chunk.Size + localX;
            if (_mutations.TryGetValue(idx, out var existing))
            {
                _mutations[idx] = new CellMutation(existing.OldBlock, newBlock, timestamp);
            }
            else
            {
                _mutations[idx] = new CellMutation(oldBlock, newBlock, timestamp);
            }
        }

        public bool TryGet(int localX, int localY, out CellMutation mutation)
        {
            EnsureInRange(localX, localY);
            return _mutations.TryGetValue(localY * Chunk.Size + localX, out mutation);
        }

        public void Clear() => _mutations.Clear();

        /// <summary>Applies every recorded mutation's <see cref="CellMutation.NewBlock"/> to <paramref name="chunk"/>.</summary>
        public void ApplyTo(IChunk chunk)
        {
            if (chunk == null) throw new ArgumentNullException(nameof(chunk));
            if (!chunk.Key.Equals(Key))
                throw new ArgumentException(
                    "delta is for " + Key + " but chunk is " + chunk.Key,
                    nameof(chunk));

            foreach (var kvp in _mutations)
            {
                var idx = kvp.Key;
                var lx  = idx % Chunk.Size;
                var ly  = idx / Chunk.Size;
                chunk.Set(lx, ly, kvp.Value.NewBlock);
            }
        }

        public IEnumerable<(int LocalX, int LocalY, CellMutation Mutation)> Enumerate()
        {
            foreach (var kvp in _mutations)
            {
                yield return (kvp.Key % Chunk.Size, kvp.Key / Chunk.Size, kvp.Value);
            }
        }

        private static void EnsureInRange(int localX, int localY)
        {
            if (localX < 0 || localX >= Chunk.Size)
                throw new ArgumentOutOfRangeException(nameof(localX), localX, "must be in [0, " + Chunk.Size + ")");
            if (localY < 0 || localY >= Chunk.Size)
                throw new ArgumentOutOfRangeException(nameof(localY), localY, "must be in [0, " + Chunk.Size + ")");
        }

        public override string ToString() => "Delta(" + Key + ", mutations=" + MutationCount + ")";
    }
}
