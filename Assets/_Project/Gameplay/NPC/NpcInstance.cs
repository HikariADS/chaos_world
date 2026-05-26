using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Internal mutable state for a single spawned NPC. The public
    /// surface (<see cref="INpc"/>) is read-only; mutation is restricted
    /// to <c>internal</c> calls so only <see cref="NpcRuntime"/> can
    /// drive the lifecycle.
    ///
    /// One instance corresponds to exactly one <see cref="NpcDefinition"/>
    /// — the runtime keeps a single instance per definition id and
    /// toggles <see cref="IsActive"/> on Spawn / Despawn.
    /// </summary>
    public sealed class NpcInstance : INpc
    {
        public NpcDefinition Definition { get; }
        public string        NpcId => Definition.Id;

        public bool IsActive       { get; private set; }
        public long SpawnedAtTicks { get; private set; }

        /// <summary>Mutable stock; owned exclusively by this instance.</summary>
        public NpcInventory Inventory { get; private set; }

        private readonly Dictionary<string, int> _remaining;

        internal NpcInstance(NpcDefinition def, long ts)
        {
            Definition     = def ?? throw new ArgumentNullException(nameof(def));
            Inventory      = def.CreateFreshInventory();
            _remaining     = new Dictionary<string, int>(def.Offers.Count, StringComparer.Ordinal);
            IsActive       = true;
            SpawnedAtTicks = ts;
            RefreshOffersInternal();
        }

        public int RemainingOf(string offerId)
        {
            if (offerId == null) return 0;
            return _remaining.TryGetValue(offerId, out var v) ? v : 0;
        }

        /// <summary>Read-only view of the remaining-offer counters (live, do not mutate).</summary>
        public IReadOnlyDictionary<string, int> RemainingByOffer => _remaining;

        // ----- internal mutators (runtime-only) -----------------------------

        /// <summary>Re-activate a previously despawned instance, refresh stock + offers, but preserve affinity (held in the runtime).</summary>
        internal void Respawn(long ts)
        {
            IsActive       = true;
            SpawnedAtTicks = ts;
            Inventory      = Definition.CreateFreshInventory();
            RefreshOffersInternal();
        }

        internal void Despawn() => IsActive = false;

        /// <summary>Decrement an offer's remaining counter; returns <c>false</c> if insufficient.</summary>
        internal bool ConsumeOffer(string offerId, int qty)
        {
            if (offerId == null) return false;
            if (qty <= 0)        return false;
            if (!_remaining.TryGetValue(offerId, out var cur) || cur < qty) return false;
            int next = cur - qty;
            _remaining[offerId] = next;
            return true;
        }

        private void RefreshOffersInternal()
        {
            _remaining.Clear();
            var offers = Definition.Offers;
            for (int i = 0; i < offers.Count; i++)
            {
                NpcOffer o = offers[i];
                _remaining[o.OfferId] = o.MaxCount;
            }
        }
    }
}
