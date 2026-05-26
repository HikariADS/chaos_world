using System;
using System.Collections.Generic;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// Hybrid procedural / fixed chunk generator.
    ///
    /// The master <see cref="WorldSeed"/> is split into named streams via
    /// <see cref="WorldSeed.Derive(string)"/> — <c>"terrain"</c>,
    /// <c>"caves"</c>, <c>"ore"</c>, <c>"structure"</c> — so each pass
    /// hashes against an independent sub-seed. Changing one pass's mixing
    /// constants cannot accidentally shift the output of another pass.
    ///
    /// Procedural passes (deterministic, seed-driven, no <c>System.Random</c>):
    ///   1. Terrain — surface height as a function of (terrainSeed, globalX).
    ///                Air above, grass at the line, dirt for the next few
    ///                cells, stone below.
    ///   2. Caves   — per-cell hash threshold carves stone/dirt back to air.
    ///   3. Resources — per-cell hash threshold flips solid stone to ore.
    ///
    /// Fixed pass:
    ///   4. Structures — every <see cref="StructurePlacement"/> whose
    ///                   footprint overlaps the chunk is stamped on top.
    ///
    /// Identical (seed, structures, key) always yields a byte-identical chunk.
    /// </summary>
    public sealed class ChunkGenerator
    {
        private readonly WorldSeed                            _seed;
        private readonly WorldSeed                            _terrainSeed;
        private readonly WorldSeed                            _caveSeed;
        private readonly WorldSeed                            _oreSeed;
        private readonly WorldSeed                            _structureSeed; // reserved for future fixed-placement procgen
        private readonly IReadOnlyList<StructurePlacement>    _structures;

        public ChunkGenerator(WorldSeed seed,
                              IReadOnlyList<StructurePlacement> structures = null)
        {
            _seed          = seed;
            _terrainSeed   = seed.Derive("terrain");
            _caveSeed      = seed.Derive("caves");
            _oreSeed       = seed.Derive("ore");
            _structureSeed = seed.Derive("structure");
            _structures    = structures ?? Array.Empty<StructurePlacement>();
        }

        public WorldSeed                          Seed       => _seed;
        public IReadOnlyList<StructurePlacement>  Structures => _structures;

        public Chunk Generate(ChunkKey key)
        {
            var chunk = new Chunk(key);

            FillTerrain   (chunk);
            CarveCaves    (chunk);
            SeedResources (chunk);
            StampStructures(chunk);

            return chunk;
        }

        // ---------------------------------------------------------------
        // Procedural passes
        // ---------------------------------------------------------------

        private void FillTerrain(Chunk c)
        {
            for (int ly = 0; ly < Chunk.Size; ly++)
            for (int lx = 0; lx < Chunk.Size; lx++)
            {
                int gx = c.Key.X * Chunk.Size + lx;
                int gy = c.Key.Y * Chunk.Size + ly;

                int height = SurfaceHeight(_terrainSeed, gx);

                ushort id;
                if      (gy >  height)        id = BlockId.Air;
                else if (gy == height)        id = BlockId.Grass;
                else if (gy >  height - 4)    id = BlockId.Dirt;
                else                          id = BlockId.Stone;

                c.SetRaw(lx, ly, new Block(id));
            }
        }

        /// <summary>
        /// Deterministic surface height as a function of (terrain-stream, globalX).
        /// Independent of Y so terrain reads identically across stacked
        /// chunks. Range: [-16, +16].
        /// </summary>
        public static int SurfaceHeight(WorldSeed terrainSeed, int globalX)
        {
            unchecked
            {
                ulong h = terrainSeed.Value ^ (((ulong)(uint)globalX) * 0x9E3779B97F4A7C15UL);
                h = WorldSeed.Mix64(h);
                return (int)(h % 33UL) - 16;
            }
        }

        private void CarveCaves(Chunk c)
        {
            int baseX = c.Key.X * Chunk.Size;
            int baseY = c.Key.Y * Chunk.Size;

            for (int ly = 0; ly < Chunk.Size; ly++)
            for (int lx = 0; lx < Chunk.Size; lx++)
            {
                var b = c.Get(lx, ly);
                if (b.Id != BlockId.Stone && b.Id != BlockId.Dirt) continue;

                ulong h = HashCellGlobal(_caveSeed.Value, baseX + lx, baseY + ly);
                if ((h & 0xFFUL) < 14) // ~5.5% carved
                    c.SetRaw(lx, ly, Block.Air);
            }
        }

        private void SeedResources(Chunk c)
        {
            int baseX = c.Key.X * Chunk.Size;
            int baseY = c.Key.Y * Chunk.Size;

            for (int ly = 0; ly < Chunk.Size; ly++)
            for (int lx = 0; lx < Chunk.Size; lx++)
            {
                if (c.Get(lx, ly).Id != BlockId.Stone) continue;

                ulong h = HashCellGlobal(_oreSeed.Value, baseX + lx, baseY + ly);
                if ((h & 0xFFUL) < 4) // ~1.5% ore
                    c.SetRaw(lx, ly, new Block(BlockId.Ore));
            }
        }

        // ---------------------------------------------------------------
        // Fixed pass
        // ---------------------------------------------------------------

        private void StampStructures(Chunk c)
        {
            int chunkBaseX = c.Key.X * Chunk.Size;
            int chunkBaseY = c.Key.Y * Chunk.Size;

            for (int i = 0; i < _structures.Count; i++)
            {
                var s = _structures[i];
                if (!s.OverlapsChunk(c.Key, Chunk.Size)) continue;

                int x0 = s.WorldX(Chunk.Size);
                int y0 = s.WorldY(Chunk.Size);

                for (int dy = 0; dy < s.Height; dy++)
                for (int dx = 0; dx < s.Width;  dx++)
                {
                    int wx = x0 + dx;
                    int wy = y0 + dy;
                    if (wx <  chunkBaseX || wx >= chunkBaseX + Chunk.Size) continue;
                    if (wy <  chunkBaseY || wy >= chunkBaseY + Chunk.Size) continue;
                    c.SetRaw(wx - chunkBaseX, wy - chunkBaseY, new Block(s.BlockId));
                }
            }
        }

        // ---------------------------------------------------------------
        // Hash helpers
        // ---------------------------------------------------------------

        private static ulong HashCellGlobal(ulong streamSeed, int globalX, int globalY)
        {
            unchecked
            {
                ulong h = streamSeed
                        ^ (((ulong)(uint)globalX) * 0x9E3779B97F4A7C15UL)
                        ^ (((ulong)(uint)globalY) * 0xBF58476D1CE4E5B9UL);
                return WorldSeed.Mix64(h);
            }
        }
    }
}
