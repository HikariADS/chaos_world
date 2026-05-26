using System;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// A world block. Pure value type; the runtime never holds a reference
    /// to a `UnityEngine.Object` for a block.
    /// </summary>
    [Serializable]
    public readonly struct Block : IEquatable<Block>
    {
        public readonly ushort Id;

        public Block(ushort id) { Id = id; }

        public static readonly Block Air = new Block(BlockId.Air);

        public bool IsAir => Id == BlockId.Air;

        public bool Equals(Block other) => Id == other.Id;
        public override bool Equals(object obj) => obj is Block b && Equals(b);
        public override int GetHashCode() => Id.GetHashCode();
        public static bool operator ==(Block a, Block b) => a.Equals(b);
        public static bool operator !=(Block a, Block b) => !a.Equals(b);

        public override string ToString() => "Block(" + Id + ")";
    }

    /// <summary>
    /// Well-known runtime block IDs. Not authored content (Content is locked
    /// and uncoupled from the runtime world); these are gameplay primitives
    /// the generator emits and the runtime understands.
    /// </summary>
    public static class BlockId
    {
        public const ushort Air       = 0;
        public const ushort Stone     = 1;
        public const ushort Dirt      = 2;
        public const ushort Grass     = 3;
        public const ushort Ore       = 4;
        public const ushort Structure = 5;
    }
}
