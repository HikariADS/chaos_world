using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Authored, immutable description of a single NPC archetype. The
    /// definition carries:
    ///
    ///   • <see cref="Id"/> / <see cref="DisplayName"/> — identity for the world.
    ///   • <see cref="Offers"/> — the menu (sell + buy) the NPC exposes.
    ///   • <see cref="InitialStock"/> — the inventory baseline that
    ///     each spawn (re)starts with.
    ///
    /// Definitions live in Content (authored once) and are passed
    /// in by Bootstrap. The NPC module never invents new definitions
    /// at runtime; <see cref="NpcResolver"/> selects only behaviour
    /// values, never identities (mirrors how Boss / Weapon work).
    /// </summary>
    public sealed class NpcDefinition
    {
        public string                            Id          { get; }
        public string                            DisplayName { get; }
        public IReadOnlyList<NpcOffer>           Offers      { get; }
        public IReadOnlyDictionary<string, int>  InitialStock { get; }

        private readonly Dictionary<string, int> _offerIndex;

        public NpcDefinition(
            string                          id,
            string                          displayName,
            IReadOnlyList<NpcOffer>         offers,
            IReadOnlyDictionary<string,int> initialStock = null)
        {
            if (string.IsNullOrEmpty(id))          throw new ArgumentException("id required", nameof(id));
            if (string.IsNullOrEmpty(displayName)) throw new ArgumentException("displayName required", nameof(displayName));
            if (offers == null)                    throw new ArgumentNullException(nameof(offers));

            Id          = id;
            DisplayName = displayName;

            var copy        = new List<NpcOffer>(offers.Count);
            var offerLookup = new Dictionary<string, int>(offers.Count, StringComparer.Ordinal);
            for (int i = 0; i < offers.Count; i++)
            {
                NpcOffer o = offers[i];
                if (offerLookup.ContainsKey(o.OfferId))
                    throw new ArgumentException("duplicate offer id: " + o.OfferId, nameof(offers));
                offerLookup[o.OfferId] = i;
                copy.Add(o);
            }
            Offers      = copy;
            _offerIndex = offerLookup;

            if (initialStock == null)
            {
                InitialStock = new Dictionary<string, int>(StringComparer.Ordinal);
            }
            else
            {
                var stockCopy = new Dictionary<string, int>(initialStock.Count, StringComparer.Ordinal);
                foreach (var kv in initialStock)
                {
                    if (kv.Key == null) throw new ArgumentException("initialStock keys must be non-null", nameof(initialStock));
                    if (kv.Value < 0)   throw new ArgumentException("initialStock counts must be non-negative", nameof(initialStock));
                    if (kv.Value > 0)
                        stockCopy[kv.Key] = kv.Value;
                }
                InitialStock = stockCopy;
            }
        }

        /// <summary>Look up an offer by id; returns <c>true</c> on hit.</summary>
        public bool TryGetOffer(string offerId, out NpcOffer offer)
        {
            if (offerId != null && _offerIndex.TryGetValue(offerId, out var i))
            {
                offer = Offers[i];
                return true;
            }
            offer = default;
            return false;
        }

        /// <summary>Build a fresh <see cref="NpcInventory"/> seeded from <see cref="InitialStock"/>.</summary>
        public NpcInventory CreateFreshInventory() => new NpcInventory(InitialStock);
    }
}
