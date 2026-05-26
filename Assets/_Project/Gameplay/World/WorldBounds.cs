using System;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// World extent, in chunk coordinates. Either <see cref="Unbounded"/>
    /// (the runtime accepts any chunk key) or a closed-interval box
    /// <see cref="Box(ChunkKey, ChunkKey)"/>.
    /// </summary>
    [Serializable]
    public readonly struct WorldBounds : IEquatable<WorldBounds>
    {
        public readonly ChunkKey Min;
        public readonly ChunkKey Max;
        public readonly bool     IsBounded;

        private WorldBounds(ChunkKey min, ChunkKey max, bool isBounded)
        {
            Min = min;
            Max = max;
            IsBounded = isBounded;
        }

        public static readonly WorldBounds Unbounded = default;

        public static WorldBounds Box(ChunkKey min, ChunkKey max)
        {
            if (max.X < min.X || max.Y < min.Y)
                throw new ArgumentException("max must be >= min", nameof(max));
            return new WorldBounds(min, max, true);
        }

        public bool Contains(ChunkKey key)
        {
            if (!IsBounded) return true;
            return key.X >= Min.X && key.X <= Max.X
                && key.Y >= Min.Y && key.Y <= Max.Y;
        }

        public bool Equals(WorldBounds other)
            => IsBounded == other.IsBounded && Min.Equals(other.Min) && Max.Equals(other.Max);

        public override bool Equals(object obj) => obj is WorldBounds b && Equals(b);
        public override int GetHashCode()
        {
            unchecked
            {
                var h = Min.GetHashCode();
                h = (h * 397) ^ Max.GetHashCode();
                h = (h * 397) ^ IsBounded.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => IsBounded ? "Bounds[" + Min + ".." + Max + "]" : "Bounds(unbounded)";
    }
}
