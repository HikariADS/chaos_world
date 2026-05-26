using System;
using NUnit.Framework;
using ChaosWorld.Data.Runtime.Common;
using ChaosWorld.Gameplay.World;

namespace ChaosWorld.Gameplay.World.Tests
{
    public sealed class ChunkTests
    {
        // ---------------- Chunk ----------------

        [Test]
        public void Empty_IsAirEverywhere_NotDirty()
        {
            var c = new Chunk(new ChunkKey(0, 0));
            Assert.IsFalse(c.IsDirty);
            for (int y = 0; y < Chunk.Size; y++)
            for (int x = 0; x < Chunk.Size; x++)
                Assert.IsTrue(c.Get(x, y).IsAir, "cell " + x + "," + y);
        }

        [Test]
        public void Set_ChangesCell_MarksDirty()
        {
            var c = new Chunk(new ChunkKey(0, 0));
            c.Set(1, 2, new Block(BlockId.Stone));

            Assert.AreEqual(BlockId.Stone, c.Get(1, 2).Id);
            Assert.IsTrue(c.IsDirty);
        }

        [Test]
        public void Set_SameValue_DoesNotMarkDirty()
        {
            var c = new Chunk(new ChunkKey(0, 0));
            // The default cell is Air; setting Air again must not flip dirty.
            c.Set(0, 0, Block.Air);
            Assert.IsFalse(c.IsDirty);
        }

        [Test]
        public void Set_OutOfRange_Throws()
        {
            var c = new Chunk(new ChunkKey(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => c.Set(-1,    0, Block.Air));
            Assert.Throws<ArgumentOutOfRangeException>(() => c.Set(Chunk.Size, 0, Block.Air));
            Assert.Throws<ArgumentOutOfRangeException>(() => c.Get(0,   -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => c.Get(0, Chunk.Size));
        }

        // ---------------- ChunkDelta + CellMutation ----------------

        [Test]
        public void Delta_Empty_HasNoMutations()
        {
            var d = new ChunkDelta(new ChunkKey(0, 0));
            Assert.IsTrue(d.IsEmpty);
            Assert.AreEqual(0, d.MutationCount);
        }

        [Test]
        public void Delta_Set_RecordsCellMutation()
        {
            var d = new ChunkDelta(new ChunkKey(0, 0));
            d.Set(3, 4, oldBlock: Block.Air, newBlock: new Block(BlockId.Dirt), timestamp: 1_000L);

            Assert.AreEqual(1, d.MutationCount);
            Assert.IsTrue(d.TryGet(3, 4, out var m));
            Assert.AreEqual(Block.Air,            m.OldBlock);
            Assert.AreEqual(BlockId.Dirt,         m.NewBlock.Id);
            Assert.AreEqual(1_000L,               m.Timestamp);
        }

        [Test]
        public void Delta_Set_Repeated_PreservesOriginalOldBlock_UpdatesNewBlockAndTimestamp()
        {
            var d = new ChunkDelta(new ChunkKey(0, 0));
            // First mutation captures pristine (Air) → Dirt.
            d.Set(3, 4, oldBlock: Block.Air,                newBlock: new Block(BlockId.Dirt),  timestamp: 1_000L);
            // Second mutation overrides to Grass at t=2_000.
            d.Set(3, 4, oldBlock: new Block(BlockId.Dirt),  newBlock: new Block(BlockId.Grass), timestamp: 2_000L);

            Assert.AreEqual(1, d.MutationCount);
            Assert.IsTrue(d.TryGet(3, 4, out var m));
            Assert.AreEqual(Block.Air,    m.OldBlock,  "OldBlock must remain the pristine value");
            Assert.AreEqual(BlockId.Grass, m.NewBlock.Id);
            Assert.AreEqual(2_000L,        m.Timestamp);
        }

        [Test]
        public void Delta_ApplyTo_AppliesNewBlock_AndMarksChunkDirty()
        {
            var key   = new ChunkKey(0, 0);
            var d     = new ChunkDelta(key);
            d.Set(0, 0, Block.Air, new Block(BlockId.Stone), timestamp: 1L);
            d.Set(5, 7, Block.Air, new Block(BlockId.Dirt),  timestamp: 2L);

            var chunk = new Chunk(key);
            Assert.IsFalse(chunk.IsDirty);

            d.ApplyTo(chunk);

            Assert.AreEqual(BlockId.Stone, chunk.Get(0, 0).Id);
            Assert.AreEqual(BlockId.Dirt,  chunk.Get(5, 7).Id);
            Assert.IsTrue(chunk.IsDirty);
        }

        [Test]
        public void Delta_ApplyTo_RejectsWrongChunk()
        {
            var d     = new ChunkDelta(new ChunkKey(0, 0));
            var chunk = new Chunk(new ChunkKey(1, 0));
            Assert.Throws<ArgumentException>(() => d.ApplyTo(chunk));
        }

        [Test]
        public void Delta_OutOfRange_Throws()
        {
            var d = new ChunkDelta(new ChunkKey(0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => d.Set(-1, 0, Block.Air, Block.Air, 0L));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => d.Set(Chunk.Size, 0, Block.Air, Block.Air, 0L));
        }

        [Test]
        public void Delta_Enumerate_YieldsEachMutation()
        {
            var d = new ChunkDelta(new ChunkKey(0, 0));
            d.Set(0, 0, Block.Air, new Block(BlockId.Stone), timestamp: 1L);
            d.Set(2, 3, Block.Air, new Block(BlockId.Dirt),  timestamp: 2L);

            int n = 0;
            foreach (var (lx, ly, m) in d.Enumerate())
            {
                n++;
                Assert.IsTrue(lx >= 0 && lx < Chunk.Size);
                Assert.IsTrue(ly >= 0 && ly < Chunk.Size);
                Assert.IsTrue(m.Timestamp == 1L || m.Timestamp == 2L);
            }
            Assert.AreEqual(2, n);
        }

        // ---------------- CellMutation ----------------

        [Test]
        public void CellMutation_Default_IsAllAir_ZeroTimestamp()
        {
            var m = default(CellMutation);
            Assert.IsTrue(m.OldBlock.IsAir);
            Assert.IsTrue(m.NewBlock.IsAir);
            Assert.AreEqual(0L, m.Timestamp);
        }

        [Test]
        public void CellMutation_Equality()
        {
            var a = new CellMutation(Block.Air, new Block(BlockId.Stone), 1L);
            var b = new CellMutation(Block.Air, new Block(BlockId.Stone), 1L);
            var c = new CellMutation(Block.Air, new Block(BlockId.Stone), 2L);

            Assert.AreEqual(a, b);
            Assert.IsTrue(a == b);
            Assert.AreNotEqual(a, c);
            Assert.IsTrue(a != c);
        }
    }
}
