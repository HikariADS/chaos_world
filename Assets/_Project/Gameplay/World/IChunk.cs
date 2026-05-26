using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// In-memory contract of a 2D world chunk. Implementations expose
    /// a fixed-size block grid and an <see cref="IsDirty"/> flag that flips
    /// to <c>true</c> the first time a cell is changed via <see cref="Set"/>.
    ///
    /// IChunk holds no rendering / tilemap state — that belongs to a
    /// future presentation-side adapter wired by Bootstrap.
    /// </summary>
    public interface IChunk
    {
        ChunkKey Key  { get; }
        int      Size { get; }

        Block Get(int localX, int localY);
        void  Set(int localX, int localY, Block block);

        /// <summary>True if any cell differs from the pristine procedural state.</summary>
        bool IsDirty { get; }
    }
}
