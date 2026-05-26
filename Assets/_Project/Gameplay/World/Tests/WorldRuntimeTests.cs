using System;
using System.Linq;
using NUnit.Framework;
using ChaosWorld.Data.Runtime.Common;
using ChaosWorld.Gameplay.World;

namespace ChaosWorld.Gameplay.World.Tests
{
    public sealed class WorldRuntimeTests
    {
        // ---------------- Generate gate ----------------

        [Test]
        public void Load_BeforeGenerate_Throws()
        {
            var w = new WorldRuntime();
            Assert.Throws<InvalidOperationException>(() => w.Load(new ChunkKey(0, 0)));
        }

        [Test]
        public void GetBlock_BeforeGenerate_Throws()
        {
            var w = new WorldRuntime();
            Assert.Throws<InvalidOperationException>(() => w.GetBlock(0, 0));
        }

        [Test]
        public void SetBlock_BeforeGenerate_Throws()
        {
            var w = new WorldRuntime();
            Assert.Throws<InvalidOperationException>(
                () => w.SetBlock(0, 0, new Block(BlockId.Stone)));
        }

        // ---------------- Streaming contract ----------------

        [Test]
        public void GetBlock_OnUnloadedChunk_Throws()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            Assert.Throws<InvalidOperationException>(() => w.GetBlock(0, 0));
        }

        [Test]
        public void SetBlock_OnUnloadedChunk_Throws()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            Assert.Throws<InvalidOperationException>(
                () => w.SetBlock(0, 0, new Block(BlockId.Stone)));
        }

        [Test]
        public void Load_Then_GetSetBlock_Works()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            w.Load(new ChunkKey(0, 0));

            Assert.DoesNotThrow(() => w.GetBlock(0, 0));
            w.SetBlock(0, 0, new Block(BlockId.Stone));
            Assert.AreEqual(BlockId.Stone, w.GetBlock(0, 0).Id);
        }

        // ---------------- Delta tracking via CellMutation ----------------

        [Test]
        public void SetBlock_RecordsCellMutation_WithOldBlock_NewBlock_Timestamp()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            w.Load(new ChunkKey(0, 0));

            // Pre-read what the generator put there so we know the pristine value.
            var pristine = w.GetBlock(3, 4);
            // Pick a *different* block to ensure the write is recorded.
            var target = pristine.Id == BlockId.Stone
                ? new Block(BlockId.Ore)
                : new Block(BlockId.Stone);

            w.AdvanceTicks(1_234L);
            w.SetBlock(3, 4, target);

            Assert.IsTrue(w.TryGetDelta(new ChunkKey(0, 0), out var delta));
            Assert.AreEqual(1, delta.MutationCount);
            Assert.IsTrue(delta.TryGet(3, 4, out var m));
            Assert.AreEqual(pristine.Id, m.OldBlock.Id, "OldBlock must capture pristine value");
            Assert.AreEqual(target.Id,   m.NewBlock.Id);
            Assert.AreEqual(1_234L,      m.Timestamp);
        }

        [Test]
        public void SetBlock_SameValue_IsNoOp_DoesNotRecordMutation()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            w.Load(new ChunkKey(0, 0));

            var pristine = w.GetBlock(3, 4);
            w.SetBlock(3, 4, pristine);

            Assert.IsFalse(w.TryGetDelta(new ChunkKey(0, 0), out var delta)
                            && !delta.IsEmpty,
                           "no-op SetBlock must not record a mutation");
        }

        [Test]
        public void SetBlock_RepeatedOnSameCell_PreservesOriginalOldBlock_UpdatesTimestamp()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            w.Load(new ChunkKey(0, 0));

            var pristine = w.GetBlock(3, 4);
            var first    = pristine.Id == BlockId.Stone ? new Block(BlockId.Ore)   : new Block(BlockId.Stone);
            var second   = pristine.Id == BlockId.Dirt  ? new Block(BlockId.Grass) : new Block(BlockId.Dirt);

            w.AdvanceTicks(100L);
            w.SetBlock(3, 4, first);

            w.AdvanceTicks(50L);
            w.SetBlock(3, 4, second);

            Assert.IsTrue(w.TryGetDelta(new ChunkKey(0, 0), out var delta));
            Assert.AreEqual(1, delta.MutationCount, "one cell, one entry");
            Assert.IsTrue(delta.TryGet(3, 4, out var m));
            Assert.AreEqual(pristine.Id, m.OldBlock.Id, "OldBlock remains the pristine value");
            Assert.AreEqual(second.Id,   m.NewBlock.Id);
            Assert.AreEqual(150L,        m.Timestamp);
        }

        [Test]
        public void SetBlock_ShowsUpInModifiedChunkKeys()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            w.Load(new ChunkKey(0, 0));

            var pristine = w.GetBlock(3, 4);
            var other    = pristine.Id == BlockId.Stone ? new Block(BlockId.Ore) : new Block(BlockId.Stone);
            w.SetBlock(3, 4, other);

            CollectionAssert.AreEquivalent(
                new[] { new ChunkKey(0, 0) },
                w.ModifiedChunkKeys.ToList());
        }

        [Test]
        public void SetBlock_Then_UnloadReload_PreservesValue()
        {
            var w = new WorldRuntime();
            w.Generate(new WorldSeed(1UL));
            var key = new ChunkKey(2, -3);
            w.Load(key);

            int wx = key.X * 32 + 1;
            int wy = key.Y * 32 + 1;
            var pre  = w.GetBlock(wx, wy);
            var newBlock = pre.Id == BlockId.Stone
                ? new Block(BlockId.Ore)
                : new Block(BlockId.Stone);

            w.SetBlock(wx, wy, newBlock);
            Assert.AreEqual(newBlock.Id, w.GetBlock(wx, wy).Id);

            w.Unload(key);
            w.Load(key);
            Assert.AreEqual(newBlock.Id, w.GetBlock(wx, wy).Id);
        }

        // ---------------- Bounds ----------------

        [Test]
        public void GetBlock_OutOfBounds_ReturnsAir()
        {
            var w = new WorldRuntime(
                WorldBounds.Box(new ChunkKey(0, 0), new ChunkKey(0, 0)));
            w.Generate(new WorldSeed(1UL));
            w.Load(new ChunkKey(0, 0));

            Assert.IsTrue(w.GetBlock(1_000, 1_000).IsAir);
        }

        [Test]
        public void SetBlock_OutOfBounds_Throws()
        {
            var w = new WorldRuntime(
                WorldBounds.Box(new ChunkKey(0, 0), new ChunkKey(0, 0)));
            w.Generate(new WorldSeed(1UL));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => w.SetBlock(1_000, 1_000, new Block(BlockId.Stone)));
        }

        // ---------------- Coord utility ----------------

        [Test]
        public void ToChunk_NegativeCoords_FloorDivides()
        {
            Assert.AreEqual(new ChunkKey( 0,  0), WorldRuntime.ToChunk( 0,  0));
            Assert.AreEqual(new ChunkKey( 0,  0), WorldRuntime.ToChunk(31, 31));
            Assert.AreEqual(new ChunkKey( 1,  0), WorldRuntime.ToChunk(32,  0));
            Assert.AreEqual(new ChunkKey(-1, -1), WorldRuntime.ToChunk(-1, -1));
            Assert.AreEqual(new ChunkKey(-1, -1), WorldRuntime.ToChunk(-32, -32));
            Assert.AreEqual(new ChunkKey(-2, -2), WorldRuntime.ToChunk(-33, -33));
        }

        // ---------------- Clock ----------------

        [Test]
        public void AdvanceTicks_AdvancesClock()
        {
            var w = new WorldRuntime();
            w.AdvanceTicks(TimeSpan.FromSeconds(2).Ticks);
            w.AdvanceTicks(TimeSpan.FromSeconds(3).Ticks);
            Assert.AreEqual(TimeSpan.FromSeconds(5), w.Clock.Time);
        }

        [Test]
        public void AdvanceTicks_NegativeDelta_Throws()
        {
            var w = new WorldRuntime();
            Assert.Throws<ArgumentOutOfRangeException>(() => w.AdvanceTicks(-1L));
        }

        // ---------------- Determinism (end-to-end) ----------------

        [Test]
        public void Generate_SameSeed_ProducesIdenticalChunks()
        {
            var key = new ChunkKey(1, -2);

            var a = new WorldRuntime(); a.Generate(new WorldSeed(123UL));
            var b = new WorldRuntime(); b.Generate(new WorldSeed(123UL));

            var ca = (Chunk)a.Load(key);
            var cb = (Chunk)b.Load(key);

            for (int y = 0; y < Chunk.Size; y++)
            for (int x = 0; x < Chunk.Size; x++)
                Assert.AreEqual(ca.Get(x, y).Id, cb.Get(x, y).Id,
                    "deterministic: same seed must yield identical chunks (cell " + x + "," + y + ")");
        }
    }
}
