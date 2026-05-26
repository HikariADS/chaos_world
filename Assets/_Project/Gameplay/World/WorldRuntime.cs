using System;
using System.Collections.Generic;
using System.Linq;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// Public façade for the runtime world.
    ///
    /// Contract:
    ///   1. <see cref="Generate"/> must be called exactly once before any
    ///      chunk / block API.
    ///   2. <see cref="Load"/> must be called for a chunk before any
    ///      <see cref="GetBlock"/> / <see cref="SetBlock"/> targeting it
    ///      ("streaming ready" — the runtime never silently loads chunks).
    ///   3. Reads of an out-of-bounds cell return <see cref="Block.Air"/>;
    ///      writes to an out-of-bounds cell throw.
    ///   4. <see cref="SetBlock"/> records a <see cref="CellMutation"/> in
    ///      the chunk's <see cref="ChunkDelta"/> with the pristine
    ///      <c>OldBlock</c>, the new <c>NewBlock</c>, and the current
    ///      <see cref="WorldClock.TimeTicks"/> as the timestamp.
    ///
    /// Holds: <see cref="Seed"/>, <see cref="Bounds"/>, <see cref="Clock"/>,
    /// and the <see cref="ChunkManager"/>. Holds no references to
    /// <c>UnityEngine</c>, no tilemap, no rendering, no AI, no combat.
    /// </summary>
    public sealed class WorldRuntime
    {
        public WorldSeed   Seed   { get; private set; }
        public WorldBounds Bounds { get; }
        public WorldClock  Clock  { get; }

        private ChunkGenerator _generator;
        private ChunkManager   _chunks;

        public WorldRuntime() : this(WorldBounds.Unbounded) { }

        public WorldRuntime(WorldBounds bounds)
        {
            Bounds = bounds;
            Clock  = new WorldClock();
        }

        public bool IsGenerated => _chunks != null;

        public int ChunkSize => Chunk.Size;

        /// <summary>
        /// Initialise the world from a seed. Optional fixed-structure list is
        /// passed to the generator. Calling Generate twice resets the runtime
        /// (loaded chunks and deltas are dropped).
        /// </summary>
        public void Generate(WorldSeed seed,
                             IReadOnlyList<StructurePlacement> structures = null)
        {
            Seed       = seed;
            _generator = new ChunkGenerator(seed, structures);
            _chunks    = new ChunkManager(_generator, Bounds);
        }

        // -------------------------------------------------------------------
        // Chunk lifecycle
        // -------------------------------------------------------------------

        public IChunk Load(ChunkKey key)
        {
            EnsureGenerated();
            return _chunks.Load(key);
        }

        public bool Unload(ChunkKey key)
        {
            EnsureGenerated();
            return _chunks.Unload(key);
        }

        public bool IsLoaded(ChunkKey key)
            => _chunks != null && _chunks.IsLoaded(key);

        public IEnumerable<ChunkKey> LoadedChunkKeys
            => _chunks != null ? _chunks.LoadedChunks.Keys : Enumerable.Empty<ChunkKey>();

        public IEnumerable<ChunkKey> ModifiedChunkKeys
            => _chunks != null ? _chunks.ModifiedChunkKeys : Enumerable.Empty<ChunkKey>();

        public bool TryGetDelta(ChunkKey key, out ChunkDelta delta)
        {
            if (_chunks == null) { delta = null; return false; }
            return _chunks.TryGetDelta(key, out delta);
        }

        // -------------------------------------------------------------------
        // Block API (world-space coordinates)
        // -------------------------------------------------------------------

        /// <summary>
        /// Read the block at a world-space cell. Out-of-bounds reads return
        /// <see cref="Block.Air"/> (acts like an infinite void). The chunk
        /// containing the cell must have been loaded first; otherwise this
        /// throws.
        /// </summary>
        public Block GetBlock(int worldX, int worldY)
        {
            EnsureGenerated();
            var key = ToChunk(worldX, worldY, out int lx, out int ly);
            if (!Bounds.Contains(key)) return Block.Air;

            var chunk = _chunks.GetLoaded(key);
            if (chunk == null)
                throw new InvalidOperationException(
                    "chunk " + key + " not loaded; call Load(key) first");

            return chunk.Get(lx, ly);
        }

        /// <summary>
        /// Write a block at a world-space cell. The chunk must be loaded.
        /// Out-of-bounds writes throw. Writes are recorded as a
        /// <see cref="CellMutation"/> in the chunk's <see cref="ChunkDelta"/>
        /// so they survive unload/reload.
        /// </summary>
        public void SetBlock(int worldX, int worldY, Block block)
        {
            EnsureGenerated();
            var key = ToChunk(worldX, worldY, out int lx, out int ly);

            if (!Bounds.Contains(key))
                throw new ArgumentOutOfRangeException(
                    nameof(worldX),
                    "cell (" + worldX + "," + worldY + ") is outside world bounds " + Bounds);

            var chunk = _chunks.GetLoaded(key);
            if (chunk == null)
                throw new InvalidOperationException(
                    "chunk " + key + " not loaded; call Load(key) first");

            var oldBlock = chunk.Get(lx, ly);
            if (oldBlock.Equals(block)) return; // no-op: don't dirty, don't record

            chunk.Set(lx, ly, block);
            _chunks.GetOrCreateDelta(key)
                   .Set(lx, ly, oldBlock, block, Clock.TimeTicks);
        }

        // -------------------------------------------------------------------
        // Time
        // -------------------------------------------------------------------

        /// <summary>Advance the world clock by <paramref name="ticks"/>. See <see cref="WorldClock.AdvanceTicks"/>.</summary>
        public void AdvanceTicks(long ticks) => Clock.AdvanceTicks(ticks);

        // -------------------------------------------------------------------
        // Coord utilities
        // -------------------------------------------------------------------

        public static ChunkKey ToChunk(int worldX, int worldY)
            => new ChunkKey(DivFloor(worldX, Chunk.Size), DivFloor(worldY, Chunk.Size));

        public static ChunkKey ToChunk(int worldX, int worldY, out int localX, out int localY)
        {
            int cx = DivFloor(worldX, Chunk.Size);
            int cy = DivFloor(worldY, Chunk.Size);
            localX = worldX - cx * Chunk.Size;
            localY = worldY - cy * Chunk.Size;
            return new ChunkKey(cx, cy);
        }

        /// <summary>Floor division, correct across negatives.</summary>
        private static int DivFloor(int a, int b)
        {
            int q = a / b;
            int r = a % b;
            if (r != 0 && ((r < 0) != (b < 0))) q--;
            return q;
        }

        private void EnsureGenerated()
        {
            if (_chunks == null)
                throw new InvalidOperationException(
                    "World has not been generated. Call Generate(seed) first.");
        }
    }
}
