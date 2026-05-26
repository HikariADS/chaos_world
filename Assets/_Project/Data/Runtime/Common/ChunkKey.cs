using System;

namespace ChaosWorld.Data.Runtime.Common
{
    /// <summary>
    /// Integer coordinate of a world chunk. Used by <see cref="WorldState"/>
    /// to track which chunks are currently considered "loaded" in the
    /// runtime model.
    /// </summary>
    [Serializable]
    public readonly struct ChunkKey : IEquatable<ChunkKey>
    {
        public readonly int X;
        public readonly int Y;

        public ChunkKey(int x, int y) { X = x; Y = y; }

        public static readonly ChunkKey Origin = default;

        public bool Equals(ChunkKey other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is ChunkKey c && Equals(c);
        public override int GetHashCode() => unchecked((X * 397) ^ Y);
        public static bool operator ==(ChunkKey a, ChunkKey b) => a.Equals(b);
        public static bool operator !=(ChunkKey a, ChunkKey b) => !a.Equals(b);

        public override string ToString() => "chunk(" + X + "," + Y + ")";
    }
}
