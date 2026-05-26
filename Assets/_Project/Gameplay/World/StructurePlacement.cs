using System;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// A fixed, authored-in-code structure (boss zone, landmark) placed at
    /// a specific world location. The generator stamps its footprint into
    /// every chunk it overlaps — multi-chunk structures are supported.
    /// </summary>
    [Serializable]
    public readonly struct StructurePlacement : IEquatable<StructurePlacement>
    {
        public readonly string  StructureId;
        /// <summary>Anchor chunk. Local offsets are measured from this chunk's origin.</summary>
        public readonly ChunkKey AnchorChunk;
        public readonly int     LocalX;
        public readonly int     LocalY;
        public readonly int     Width;
        public readonly int     Height;
        public readonly ushort  BlockId;

        public StructurePlacement(
            string  structureId,
            ChunkKey anchorChunk,
            int     localX,
            int     localY,
            int     width,
            int     height,
            ushort  blockId)
        {
            if (width  <= 0) throw new ArgumentOutOfRangeException(nameof(width),  "must be > 0");
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height), "must be > 0");

            StructureId = structureId ?? string.Empty;
            AnchorChunk = anchorChunk;
            LocalX      = localX;
            LocalY      = localY;
            Width       = width;
            Height      = height;
            BlockId     = blockId;
        }

        /// <summary>
        /// World-space top-left (inclusive). Lets callers reason about the
        /// footprint without knowing the chunk size internally.
        /// </summary>
        public int WorldX(int chunkSize) => AnchorChunk.X * chunkSize + LocalX;
        public int WorldY(int chunkSize) => AnchorChunk.Y * chunkSize + LocalY;

        /// <summary>True if the structure's footprint intersects <paramref name="key"/>.</summary>
        public bool OverlapsChunk(ChunkKey key, int chunkSize)
        {
            var x0 = WorldX(chunkSize);
            var y0 = WorldY(chunkSize);
            var x1 = x0 + Width;
            var y1 = y0 + Height;

            var cx0 = key.X * chunkSize;
            var cy0 = key.Y * chunkSize;
            var cx1 = cx0 + chunkSize;
            var cy1 = cy0 + chunkSize;

            return x0 < cx1 && x1 > cx0 && y0 < cy1 && y1 > cy0;
        }

        public bool Equals(StructurePlacement other)
            => string.Equals(StructureId, other.StructureId, StringComparison.Ordinal)
               && AnchorChunk.Equals(other.AnchorChunk)
               && LocalX == other.LocalX && LocalY == other.LocalY
               && Width  == other.Width  && Height == other.Height
               && BlockId == other.BlockId;

        public override bool Equals(object obj) => obj is StructurePlacement s && Equals(s);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = StructureId == null ? 0 : StructureId.GetHashCode();
                h = (h * 397) ^ AnchorChunk.GetHashCode();
                h = (h * 397) ^ LocalX;
                h = (h * 397) ^ LocalY;
                h = (h * 397) ^ Width;
                h = (h * 397) ^ Height;
                h = (h * 397) ^ BlockId.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => StructureId + "@" + AnchorChunk + "+(" + LocalX + "," + LocalY +
               ") " + Width + "x" + Height + " id=" + BlockId;
    }
}
