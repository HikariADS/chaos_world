using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Per-NPC mutable item stock, keyed by item id (string — see
    /// <see cref="NpcOffer.ItemId"/> for the sibling-boundary rationale).
    /// Counts are non-negative <see cref="int"/>; zero entries are
    /// pruned so iteration matches "what the NPC is actually holding".
    ///
    /// The class is mutable on purpose: <see cref="NpcRuntime"/> owns
    /// the live instance and applies trades against it. Callers outside
    /// the runtime should treat it as read-only and inspect via
    /// <see cref="NpcSnapshot"/>.
    /// </summary>
    public sealed class NpcInventory
    {
        private readonly Dictionary<string, int> _stock;

        public NpcInventory()
        {
            _stock = new Dictionary<string, int>(StringComparer.Ordinal);
        }

        /// <summary>Construct with a baseline stock; the supplied dictionary is defensively copied.</summary>
        public NpcInventory(IReadOnlyDictionary<string, int> initial)
        {
            if (initial == null) throw new ArgumentNullException(nameof(initial));
            _stock = new Dictionary<string, int>(initial.Count, StringComparer.Ordinal);
            foreach (var kv in initial)
            {
                if (kv.Key == null) throw new ArgumentException("inventory keys must be non-null", nameof(initial));
                if (kv.Value < 0)   throw new ArgumentException("inventory counts must be non-negative", nameof(initial));
                if (kv.Value > 0)
                    _stock[kv.Key] = kv.Value;
            }
        }

        public int Count(string itemId)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            return _stock.TryGetValue(itemId, out var v) ? v : 0;
        }

        public bool Contains(string itemId) => itemId != null && _stock.ContainsKey(itemId);

        public IReadOnlyDictionary<string, int> Stock => _stock;

        /// <summary>Total number of distinct item ids currently held.</summary>
        public int DistinctItemCount => _stock.Count;

        public void Add(string itemId, int count)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (count <= 0)     throw new ArgumentOutOfRangeException(nameof(count), "count must be positive");

            if (_stock.TryGetValue(itemId, out var current))
                _stock[itemId] = current + count;
            else
                _stock[itemId] = count;
        }

        /// <summary>
        /// Remove <paramref name="count"/> of <paramref name="itemId"/>.
        /// Returns <c>false</c> (and mutates nothing) if the stock is
        /// insufficient. Zero entries are pruned.
        /// </summary>
        public bool Remove(string itemId, int count)
        {
            if (itemId == null) throw new ArgumentNullException(nameof(itemId));
            if (count <= 0)     throw new ArgumentOutOfRangeException(nameof(count), "count must be positive");

            if (!_stock.TryGetValue(itemId, out var current) || current < count)
                return false;

            int next = current - count;
            if (next == 0) _stock.Remove(itemId);
            else           _stock[itemId] = next;
            return true;
        }

        /// <summary>Defensive snapshot of the current stock map.</summary>
        public IReadOnlyDictionary<string, int> SnapshotCopy()
        {
            var copy = new Dictionary<string, int>(_stock.Count, StringComparer.Ordinal);
            foreach (var kv in _stock) copy[kv.Key] = kv.Value;
            return copy;
        }
    }
}
