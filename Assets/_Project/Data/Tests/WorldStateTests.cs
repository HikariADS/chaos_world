using System.Collections.Generic;
using NUnit.Framework;
using ChaosWorld.Data.Runtime;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Data.Tests
{
    public sealed class WorldStateTests
    {
        [Test]
        public void Empty_HasSafeDefaults()
        {
            var w = WorldState.Empty;

            Assert.AreEqual(0,  w.Seed);
            Assert.AreEqual(0L, w.TimeTicks);
            Assert.AreEqual(0,  w.ModifiedChunks.Count);
            Assert.AreSame(WorldEcologyState.Empty, w.Ecology);
        }

        [Test]
        public void Constructor_FillsAllFields()
        {
            var modified = new List<ChunkKey> { new ChunkKey(0, 0), new ChunkKey(1, 0) };
            var ecology  = new WorldEcologyState(killCount: 9);
            var w = new WorldState(seed: 1234, timeTicks: 100_000L, modifiedChunks: modified, ecology: ecology);

            Assert.AreEqual(1234,     w.Seed);
            Assert.AreEqual(100_000L, w.TimeTicks);
            Assert.AreEqual(2,        w.ModifiedChunks.Count);
            Assert.AreEqual(9,        w.Ecology.KillCount);
        }

        [Test]
        public void With_DoesNotMutateOriginalChunkDelta()
        {
            var w1 = new WorldState(seed: 42, modifiedChunks: new[] { new ChunkKey(0, 0) });
            var w2 = w1.With(modifiedChunks: new[] { new ChunkKey(0, 0), new ChunkKey(0, 1) });

            Assert.AreEqual(1, w1.ModifiedChunks.Count, "original delta untouched");
            Assert.AreEqual(2, w2.ModifiedChunks.Count);
        }

        [Test]
        public void With_EcologyAdvances()
        {
            var w1 = new WorldState(seed: 1);
            var w2 = w1.With(ecology: w1.Ecology.With(killCount: 5));

            Assert.AreEqual(5, w2.Ecology.KillCount);
            Assert.AreEqual(0, w1.Ecology.KillCount, "previous ecology untouched");
        }

        [Test]
        public void Time_DerivedFromTicks()
        {
            var w = new WorldState(timeTicks: System.TimeSpan.FromMinutes(2).Ticks);
            Assert.AreEqual(120, w.Time.TotalSeconds, 0.001);
        }

        [Test]
        public void ModifiedChunks_IsPersistentDelta_NotStreaming()
        {
            // Stage a player modification, then "stream out" - the delta must remain.
            var modified = new[] { new ChunkKey(3, 7) };
            var w = new WorldState(seed: 1, modifiedChunks: modified);

            // No "unload" API: the field is a persistent delta. A non-empty
            // delta survives any state transition that does not explicitly
            // overwrite it.
            var w2 = w.With(seed: 2);

            Assert.AreEqual(1, w2.ModifiedChunks.Count);
            Assert.AreEqual(new ChunkKey(3, 7), w2.ModifiedChunks[0]);
        }

        [Test]
        public void ChunkKey_EqualityWorks()
        {
            Assert.IsTrue(new ChunkKey(2, 3) == new ChunkKey(2, 3));
            Assert.IsTrue(new ChunkKey(2, 3) != new ChunkKey(2, 4));
        }
    }
}
