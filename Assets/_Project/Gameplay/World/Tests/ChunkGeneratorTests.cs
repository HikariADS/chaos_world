using System.Collections.Generic;
using NUnit.Framework;
using ChaosWorld.Data.Runtime.Common;
using ChaosWorld.Gameplay.World;

namespace ChaosWorld.Gameplay.World.Tests
{
    public sealed class ChunkGeneratorTests
    {
        [Test]
        public void Generate_IsDeterministic_ForSameSeedAndKey()
        {
            var gen = new ChunkGenerator(new WorldSeed(42UL));
            var a = gen.Generate(new ChunkKey(0, 0));
            var b = gen.Generate(new ChunkKey(0, 0));
            for (int y = 0; y < Chunk.Size; y++)
            for (int x = 0; x < Chunk.Size; x++)
                Assert.AreEqual(a.Get(x, y).Id, b.Get(x, y).Id, "cell " + x + "," + y);
        }

        [Test]
        public void Generate_DifferentSeed_ProducesDifferentOutput()
        {
            var key = new ChunkKey(0, 0);
            var a = new ChunkGenerator(new WorldSeed(1UL)).Generate(key);
            var b = new ChunkGenerator(new WorldSeed(2UL)).Generate(key);

            bool anyDifferent = false;
            for (int y = 0; y < Chunk.Size && !anyDifferent; y++)
            for (int x = 0; x < Chunk.Size && !anyDifferent; x++)
                if (a.Get(x, y).Id != b.Get(x, y).Id) anyDifferent = true;

            Assert.IsTrue(anyDifferent, "different seeds must change at least one cell");
        }

        [Test]
        public void Generate_FreshChunk_IsNotDirty()
        {
            var c = new ChunkGenerator(new WorldSeed(99UL)).Generate(new ChunkKey(0, 0));
            Assert.IsFalse(c.IsDirty, "pristine generation must not flip IsDirty");
        }

        [Test]
        public void Generate_SurfaceFollowsHeightFunction()
        {
            var seed = new WorldSeed(7UL);
            var key  = new ChunkKey(0, 0);
            var c    = new ChunkGenerator(seed).Generate(key);

            var terrainSeed = seed.Derive("terrain");

            for (int lx = 0; lx < Chunk.Size; lx++)
            {
                int gx = key.X * Chunk.Size + lx;
                int h  = ChunkGenerator.SurfaceHeight(terrainSeed, gx);

                int ly = h - key.Y * Chunk.Size;
                if (ly < 0 || ly >= Chunk.Size) continue;

                var id = c.Get(lx, ly).Id;
                // Caves may carve grass to air; accept both.
                Assert.IsTrue(
                    id == BlockId.Grass || id == BlockId.Air,
                    "surface cell at lx=" + lx + " ly=" + ly + " was " + id);
            }
        }

        [Test]
        public void Generate_StructureStampsBlockId()
        {
            var seed   = new WorldSeed(13UL);
            var anchor = new ChunkKey(0, 0);
            var placements = new List<StructurePlacement>
            {
                new StructurePlacement(
                    structureId: "boss_arena",
                    anchorChunk: anchor,
                    localX: 4, localY: 4,
                    width:  3, height: 3,
                    blockId: BlockId.Structure),
            };
            var gen = new ChunkGenerator(seed, placements);
            var c   = gen.Generate(anchor);

            for (int dy = 0; dy < 3; dy++)
            for (int dx = 0; dx < 3; dx++)
                Assert.AreEqual(BlockId.Structure, c.Get(4 + dx, 4 + dy).Id,
                    "structure cell " + dx + "," + dy);
        }

        [Test]
        public void Generate_StructureOnlyAffectsOverlappingChunks()
        {
            var placements = new List<StructurePlacement>
            {
                new StructurePlacement(
                    structureId: "boss_arena",
                    anchorChunk: new ChunkKey(0, 0),
                    localX: 4, localY: 4,
                    width: 3, height: 3,
                    blockId: BlockId.Structure),
            };
            var gen = new ChunkGenerator(new WorldSeed(13UL), placements);

            var farChunk = gen.Generate(new ChunkKey(5, 5));
            for (int y = 0; y < Chunk.Size; y++)
            for (int x = 0; x < Chunk.Size; x++)
                Assert.AreNotEqual(BlockId.Structure, farChunk.Get(x, y).Id);
        }

        [Test]
        public void Generate_MultiChunkStructure_StampsAcrossBorder()
        {
            var anchor = new ChunkKey(0, 0);
            var placements = new List<StructurePlacement>
            {
                new StructurePlacement(
                    structureId: "landmark_wall",
                    anchorChunk: anchor,
                    localX: Chunk.Size - 2, localY: 0,
                    width: 4, height: 1,
                    blockId: BlockId.Structure),
            };
            var gen   = new ChunkGenerator(new WorldSeed(1UL), placements);
            var left  = gen.Generate(new ChunkKey(0, 0));
            var right = gen.Generate(new ChunkKey(1, 0));

            Assert.AreEqual(BlockId.Structure, left .Get(Chunk.Size - 2, 0).Id);
            Assert.AreEqual(BlockId.Structure, left .Get(Chunk.Size - 1, 0).Id);
            Assert.AreEqual(BlockId.Structure, right.Get(0, 0).Id);
            Assert.AreEqual(BlockId.Structure, right.Get(1, 0).Id);
        }
    }
}
