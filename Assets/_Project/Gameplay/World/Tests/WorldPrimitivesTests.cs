using System;
using NUnit.Framework;
using ChaosWorld.Data.Runtime.Common;
using ChaosWorld.Gameplay.World;

namespace ChaosWorld.Gameplay.World.Tests
{
    public sealed class WorldPrimitivesTests
    {
        // ---------------- WorldSeed: DeriveChunkSeed ----------------

        [Test]
        public void Seed_DeriveChunkSeed_IsDeterministic()
        {
            var seed = new WorldSeed(12345UL);
            var a = seed.DeriveChunkSeed(new ChunkKey(3, -7));
            var b = seed.DeriveChunkSeed(new ChunkKey(3, -7));
            Assert.AreEqual(a, b);
        }

        [Test]
        public void Seed_DifferentKeys_ProduceDifferentChunkSeeds()
        {
            var seed = new WorldSeed(12345UL);
            var a = seed.DeriveChunkSeed(new ChunkKey(0, 0));
            var b = seed.DeriveChunkSeed(new ChunkKey(1, 0));
            var c = seed.DeriveChunkSeed(new ChunkKey(0, 1));
            Assert.AreNotEqual(a, b);
            Assert.AreNotEqual(a, c);
            Assert.AreNotEqual(b, c);
        }

        [Test]
        public void Seed_DifferentSeeds_ProduceDifferentChunkSeeds()
        {
            var a = new WorldSeed(1UL).DeriveChunkSeed(new ChunkKey(0, 0));
            var b = new WorldSeed(2UL).DeriveChunkSeed(new ChunkKey(0, 0));
            Assert.AreNotEqual(a, b);
        }

        // ---------------- WorldSeed: Derive(string) ----------------

        [Test]
        public void Seed_Derive_IsDeterministic_PerStream()
        {
            var seed = new WorldSeed(99UL);
            var a = seed.Derive("terrain");
            var b = seed.Derive("terrain");
            Assert.AreEqual(a, b);
        }

        [Test]
        public void Seed_Derive_DifferentStreams_ProduceDifferentSeeds()
        {
            var seed     = new WorldSeed(99UL);
            var terrain  = seed.Derive("terrain");
            var ore      = seed.Derive("ore");
            var structs  = seed.Derive("structure");
            Assert.AreNotEqual(terrain, ore);
            Assert.AreNotEqual(terrain, structs);
            Assert.AreNotEqual(ore,     structs);
        }

        [Test]
        public void Seed_Derive_DifferentMasterSeeds_DivergeOnSameStream()
        {
            var a = new WorldSeed(1UL).Derive("terrain");
            var b = new WorldSeed(2UL).Derive("terrain");
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void Seed_Derive_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new WorldSeed(1UL).Derive(null));
        }

        // ---------------- WorldBounds ----------------

        [Test]
        public void Bounds_Unbounded_AlwaysContains()
        {
            var b = WorldBounds.Unbounded;
            Assert.IsFalse(b.IsBounded);
            Assert.IsTrue(b.Contains(new ChunkKey(0, 0)));
            Assert.IsTrue(b.Contains(new ChunkKey(int.MinValue, int.MaxValue)));
        }

        [Test]
        public void Bounds_Box_RespectsMinMax_Inclusive()
        {
            var b = WorldBounds.Box(new ChunkKey(-2, -2), new ChunkKey(2, 2));
            Assert.IsTrue (b.Contains(new ChunkKey(-2, -2)));
            Assert.IsTrue (b.Contains(new ChunkKey( 2,  2)));
            Assert.IsTrue (b.Contains(new ChunkKey( 0,  0)));
            Assert.IsFalse(b.Contains(new ChunkKey(-3,  0)));
            Assert.IsFalse(b.Contains(new ChunkKey( 3,  0)));
        }

        [Test]
        public void Bounds_Box_InvalidRange_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => WorldBounds.Box(new ChunkKey(2, 0), new ChunkKey(0, 0)));
        }

        // ---------------- WorldClock (AdvanceTicks only) ----------------

        [Test]
        public void Clock_StartsAtZero()
        {
            var c = new WorldClock();
            Assert.AreEqual(0L, c.TimeTicks);
            Assert.AreEqual(TimeSpan.Zero, c.Time);
        }

        [Test]
        public void Clock_AdvanceTicks_Accumulates()
        {
            var c = new WorldClock();
            c.AdvanceTicks(TimeSpan.FromSeconds(2).Ticks);
            c.AdvanceTicks(TimeSpan.FromSeconds(3).Ticks);
            Assert.AreEqual(TimeSpan.FromSeconds(5), c.Time);
        }

        [Test]
        public void Clock_AdvanceTicks_Negative_Throws()
        {
            var c = new WorldClock();
            Assert.Throws<ArgumentOutOfRangeException>(() => c.AdvanceTicks(-1L));
        }

        [Test]
        public void Clock_AdvanceTicks_Zero_IsNoOp()
        {
            var c = new WorldClock();
            c.AdvanceTicks(123L);
            c.AdvanceTicks(0L);
            Assert.AreEqual(123L, c.TimeTicks);
        }

        [Test]
        public void Clock_Reset_SetsTime()
        {
            var c = new WorldClock();
            c.AdvanceTicks(TimeSpan.FromSeconds(5).Ticks);
            c.Reset();
            Assert.AreEqual(0L, c.TimeTicks);
        }

        // ---------------- StructurePlacement ----------------

        [Test]
        public void Structure_Overlap_FullyInsideAnchor()
        {
            var s = new StructurePlacement(
                structureId: "boss_arena",
                anchorChunk: new ChunkKey(0, 0),
                localX: 4, localY: 4, width: 8, height: 8,
                blockId: BlockId.Structure);

            Assert.IsTrue (s.OverlapsChunk(new ChunkKey(0, 0), Chunk.Size));
            Assert.IsFalse(s.OverlapsChunk(new ChunkKey(1, 0), Chunk.Size));
        }

        [Test]
        public void Structure_Overlap_MultiChunk()
        {
            var s = new StructurePlacement(
                structureId: "landmark_wall",
                anchorChunk: new ChunkKey(0, 0),
                localX: Chunk.Size - 2, localY: 0,
                width: 4, height: 2,
                blockId: BlockId.Structure);

            Assert.IsTrue(s.OverlapsChunk(new ChunkKey(0, 0), Chunk.Size));
            Assert.IsTrue(s.OverlapsChunk(new ChunkKey(1, 0), Chunk.Size));
            Assert.IsFalse(s.OverlapsChunk(new ChunkKey(0, 1), Chunk.Size));
        }

        [Test]
        public void Structure_InvalidSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new StructurePlacement("x", new ChunkKey(0, 0), 0, 0, 0, 4, BlockId.Stone));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new StructurePlacement("x", new ChunkKey(0, 0), 0, 0, 4, -1, BlockId.Stone));
        }
    }
}
