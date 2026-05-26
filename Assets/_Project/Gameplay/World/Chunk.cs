using System;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// Concrete chunk: a fixed-size grid of <see cref="Block"/> values
    /// addressed by local (x, y) in [0, <see cref="Size"/>).
    ///
    /// The generator writes through <see cref="SetRaw"/> (does not flip
    /// <see cref="IsDirty"/>); player / delta writes go through
    /// <see cref="Set"/> (flips dirty the first time a cell actually changes).
    /// </summary>
    public sealed class Chunk : IChunk
    {
        public const int Size = 32;

        public ChunkKey Key { get; }
        int IChunk.Size     => Size;

        public bool IsDirty { get; private set; }

        private readonly Block[] _blocks;

        public Chunk(ChunkKey key)
        {
            Key     = key;
            _blocks = new Block[Size * Size];
        }

        public Block Get(int localX, int localY)
        {
            EnsureInRange(localX, localY);
            return _blocks[localY * Size + localX];
        }

        public void Set(int localX, int localY, Block block)
        {
            EnsureInRange(localX, localY);
            var idx = localY * Size + localX;
            if (_blocks[idx].Equals(block)) return; // no-op
            _blocks[idx] = block;
            IsDirty = true;
        }

        /// <summary>
        /// Generator-only write. Bypasses the <see cref="IsDirty"/> flag so a
        /// freshly generated chunk reports <c>IsDirty == false</c>.
        /// </summary>
        internal void SetRaw(int localX, int localY, Block block)
        {
            EnsureInRange(localX, localY);
            _blocks[localY * Size + localX] = block;
        }

        private static void EnsureInRange(int localX, int localY)
        {
            if (localX < 0 || localX >= Size)
                throw new ArgumentOutOfRangeException(nameof(localX), localX, "must be in [0, " + Size + ")");
            if (localY < 0 || localY >= Size)
                throw new ArgumentOutOfRangeException(nameof(localY), localY, "must be in [0, " + Size + ")");
        }

        public override string ToString() => "Chunk(" + Key + ", dirty=" + IsDirty + ")";
    }
}
