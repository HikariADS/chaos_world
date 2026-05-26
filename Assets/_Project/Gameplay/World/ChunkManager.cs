using System;
using System.Collections.Generic;
using System.Linq;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// Owns the set of currently-loaded chunks and the persistent in-memory
    /// deltas. Knows nothing about world coordinates — block-space lives
    /// in <see cref="WorldRuntime"/>.
    ///
    /// Chunk lifecycle:
    ///   Load(key)
    ///     ├── if already loaded → return cached
    ///     ├── if out of bounds  → throw
    ///     └── else
    ///           ├── generator.Generate(key)     pristine procedural
    ///           ├── if delta[key] exists       → delta.ApplyTo(chunk)
    ///           └── cache it
    ///
    ///   Unload(key)
    ///     ├── drop cached Chunk
    ///     └── delta[key] is retained (persistent across unload/reload)
    /// </summary>
    public sealed class ChunkManager
    {
        private readonly ChunkGenerator                         _generator;
        private readonly WorldBounds                            _bounds;
        private readonly Dictionary<ChunkKey, Chunk>            _loaded = new Dictionary<ChunkKey, Chunk>();
        private readonly Dictionary<ChunkKey, ChunkDelta>       _deltas = new Dictionary<ChunkKey, ChunkDelta>();

        public ChunkManager(ChunkGenerator generator, WorldBounds bounds)
        {
            _generator = generator ?? throw new ArgumentNullException(nameof(generator));
            _bounds    = bounds;
        }

        public WorldBounds Bounds => _bounds;
        public int         LoadedCount => _loaded.Count;
        public int         DeltaCount  => _deltas.Count;

        public IReadOnlyDictionary<ChunkKey, Chunk> LoadedChunks => _loaded;

        /// <summary>Keys of chunks with at least one recorded mutation.</summary>
        public IEnumerable<ChunkKey> ModifiedChunkKeys
        {
            get
            {
                foreach (var kvp in _deltas)
                    if (!kvp.Value.IsEmpty)
                        yield return kvp.Key;
            }
        }

        public bool IsLoaded(ChunkKey key) => _loaded.ContainsKey(key);

        public IChunk Load(ChunkKey key)
        {
            if (!_bounds.Contains(key))
                throw new ArgumentOutOfRangeException(nameof(key), key, "chunk outside world bounds " + _bounds);

            if (_loaded.TryGetValue(key, out var cached))
                return cached;

            var chunk = _generator.Generate(key);
            if (_deltas.TryGetValue(key, out var delta) && !delta.IsEmpty)
                delta.ApplyTo(chunk);

            _loaded[key] = chunk;
            return chunk;
        }

        public bool Unload(ChunkKey key)
        {
            return _loaded.Remove(key);
            // Delta is intentionally retained: re-loading must restore changes.
        }

        public IChunk GetLoaded(ChunkKey key)
            => _loaded.TryGetValue(key, out var c) ? c : null;

        /// <summary>Get the delta for <paramref name="key"/>, creating an empty one if needed.</summary>
        public ChunkDelta GetOrCreateDelta(ChunkKey key)
        {
            if (!_deltas.TryGetValue(key, out var d))
            {
                d = new ChunkDelta(key);
                _deltas[key] = d;
            }
            return d;
        }

        public bool TryGetDelta(ChunkKey key, out ChunkDelta delta)
            => _deltas.TryGetValue(key, out delta);

        /// <summary>Drop a chunk's recorded delta (useful for tests / explicit revert).</summary>
        public bool DiscardDelta(ChunkKey key) => _deltas.Remove(key);
    }
}
