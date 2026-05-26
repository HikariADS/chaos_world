using System;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// Master world seed. Drives deterministic per-chunk generation via
    /// <see cref="DeriveChunkSeed"/> and per-stream sub-seeds via
    /// <see cref="Derive(string)"/>. No <c>System.Random</c> and no
    /// <c>string.GetHashCode</c>: stays bit-stable across runtimes and
    /// platforms.
    /// </summary>
    [Serializable]
    public readonly struct WorldSeed : IEquatable<WorldSeed>
    {
        public readonly ulong Value;

        public WorldSeed(ulong value) { Value = value; }
        public WorldSeed(int   value) { Value = (uint)value; }

        public static readonly WorldSeed Default = new WorldSeed(0UL);

        /// <summary>
        /// Derive a named sub-seed for a generation stream. Different
        /// <paramref name="stream"/> values produce different seeds with
        /// overwhelming probability; the same name always produces the
        /// same seed.
        ///
        /// Used by <see cref="ChunkGenerator"/> to split the world seed
        /// into independent streams — e.g. <c>"terrain"</c>, <c>"caves"</c>,
        /// <c>"ore"</c>, <c>"structure"</c> — so changing the carving
        /// algorithm cannot affect ore placement.
        /// </summary>
        public WorldSeed Derive(string stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            ulong h = HashStringFnv1a64(stream);
            return new WorldSeed(Mix64(Value ^ h));
        }

        /// <summary>
        /// Mix the master seed with the chunk coordinates to produce a
        /// stable per-chunk seed. Same (seed, key) always returns the same
        /// result; differs across chunks.
        /// </summary>
        public ulong DeriveChunkSeed(ChunkKey key)
        {
            unchecked
            {
                ulong s = Value;
                s ^= ((ulong)(uint)key.X) * 0x9E3779B97F4A7C15UL;
                s ^= ((ulong)(uint)key.Y) * 0xBF58476D1CE4E5B9UL;
                return Mix64(s);
            }
        }

        /// <summary>SplitMix64 finalizer — high-quality, deterministic, no state.</summary>
        public static ulong Mix64(ulong z)
        {
            unchecked
            {
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>
        /// FNV-1a 64-bit. Stable, deterministic, no platform variability
        /// (unlike <c>string.GetHashCode</c> which is randomised by default
        /// on modern .NET).
        /// </summary>
        private static ulong HashStringFnv1a64(string s)
        {
            const ulong offset = 14695981039346656037UL;
            const ulong prime  = 1099511628211UL;
            ulong h = offset;
            unchecked
            {
                for (int i = 0; i < s.Length; i++)
                {
                    h ^= s[i];
                    h *= prime;
                }
            }
            return h;
        }

        public bool Equals(WorldSeed other) => Value == other.Value;
        public override bool Equals(object obj) => obj is WorldSeed s && Equals(s);
        public override int GetHashCode() => Value.GetHashCode();
        public static bool operator ==(WorldSeed a, WorldSeed b) => a.Equals(b);
        public static bool operator !=(WorldSeed a, WorldSeed b) => !a.Equals(b);

        public override string ToString() => "Seed(" + Value + ")";
    }
}
