using System;
using System.Linq;
using NUnit.Framework;
using ChaosWorld.Data.Runtime.Common;
using ChaosWorld.Gameplay.World;

namespace ChaosWorld.Gameplay.World.Tests
{
    public sealed class ChunkManagerTests
    {
        private static ChunkManager NewManager(WorldBounds bounds = default)
        {
            var gen = new ChunkGenerator(new WorldSeed(42UL));
            return new ChunkManager(gen, bounds);
        }

        [Test]
        public void Load_CachesAndReusesChunk()
        {
            var mgr = NewManager();
            var key = new ChunkKey(0, 0);

            var first  = mgr.Load(key);
            var second = mgr.Load(key);

            Assert.AreSame(first, second, "Load must be idempotent and cached");
            Assert.AreEqual(1, mgr.LoadedCount);
        }

        [Test]
        public void Load_OutOfBounds_Throws()
        {
            var mgr = NewManager(WorldBounds.Box(new ChunkKey(0, 0), new ChunkKey(1, 1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => mgr.Load(new ChunkKey(2, 0)));
        }

        [Test]
        public void Unload_DropsCachedChunk_RetainsDelta()
        {
            var mgr = NewManager();
            var key = new ChunkKey(0, 0);

            mgr.Load(key);
            mgr.GetOrCreateDelta(key)
               .Set(0, 0, Block.Air, new Block(BlockId.Stone), timestamp: 10L);

            Assert.IsTrue(mgr.Unload(key));
            Assert.IsFalse(mgr.IsLoaded(key));
            Assert.AreEqual(0, mgr.LoadedCount);

            Assert.IsTrue(mgr.TryGetDelta(key, out var delta));
            Assert.AreEqual(1, delta.MutationCount, "delta must survive unload");
            Assert.IsTrue(delta.TryGet(0, 0, out var m));
            Assert.AreEqual(BlockId.Stone, m.NewBlock.Id);
        }

        [Test]
        public void Load_AfterUnload_ReappliesDelta_AndMarksDirty()
        {
            var mgr = NewManager();
            var key = new ChunkKey(2, -1);

            var first = mgr.Load(key);
            mgr.GetOrCreateDelta(key)
               .Set(0, 0, Block.Air, new Block(BlockId.Stone), timestamp: 5L);
            mgr.GetOrCreateDelta(key)
               .Set(5, 7, Block.Air, new Block(BlockId.Dirt),  timestamp: 6L);
            mgr.Unload(key);

            var reloaded = mgr.Load(key);

            Assert.AreNotSame(first, reloaded, "must be a fresh chunk instance");
            Assert.AreEqual(BlockId.Stone, reloaded.Get(0, 0).Id);
            Assert.AreEqual(BlockId.Dirt,  reloaded.Get(5, 7).Id);
            Assert.IsTrue(reloaded.IsDirty);
        }

        [Test]
        public void ModifiedChunkKeys_ListsAllChunksWithDelta()
        {
            var mgr = NewManager();
            var a   = new ChunkKey(0, 0);
            var b   = new ChunkKey(1, 0);

            mgr.Load(a);
            mgr.Load(b);
            mgr.GetOrCreateDelta(a)
               .Set(0, 0, Block.Air, new Block(BlockId.Stone), timestamp: 1L);

            var modified = mgr.ModifiedChunkKeys.ToList();
            CollectionAssert.AreEquivalent(new[] { a }, modified);
        }

        [Test]
        public void DiscardDelta_RemovesTrackedMutations()
        {
            var mgr = NewManager();
            var key = new ChunkKey(0, 0);
            mgr.GetOrCreateDelta(key)
               .Set(1, 1, Block.Air, new Block(BlockId.Stone), timestamp: 1L);

            Assert.IsTrue(mgr.DiscardDelta(key));
            Assert.IsFalse(mgr.TryGetDelta(key, out _));
        }
    }
}
