using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Gameplay.NPC.Events;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Single entry point for the NPC module. Owns:
    ///
    ///   • Live instances (one per <see cref="NpcDefinition"/> id) and
    ///     their per-spawn inventory + offer counters.
    ///   • Per-(visitor, NPC) affinity memory — preserved across
    ///     Despawn / Respawn cycles so the world remembers.
    ///
    /// Public surface matches the spec's <em>Expose</em> list exactly:
    /// Spawn, Despawn, Trade, RecordInteraction, EvaluateAffinity, Snapshot.
    ///
    /// Deterministic. No <see cref="System.Random"/>. No save, no UI, no
    /// AI, no combat ownership. Cross-module communication happens via
    /// the event bus (the runtime <em>publishes</em>; nothing in this
    /// module subscribes to anyone else).
    /// </summary>
    public sealed class NpcRuntime
    {
        private readonly NpcResolver _resolver;
        private readonly IEventBus   _bus; // may be null

        private readonly Dictionary<string, NpcInstance>                _instances; // npcId → instance
        private readonly Dictionary<string, Dictionary<string, NpcAffinity>> _affinity;  // visitorId → npcId → affinity

        public NpcRuntime(NpcResolver resolver, IEventBus bus = null)
        {
            _resolver  = resolver ?? throw new ArgumentNullException(nameof(resolver));
            _bus       = bus;
            _instances = new Dictionary<string, NpcInstance>(StringComparer.Ordinal);
            _affinity  = new Dictionary<string, Dictionary<string, NpcAffinity>>(StringComparer.Ordinal);
        }

        // ----- Lookup ------------------------------------------------------

        public bool TryGetNpc(string npcId, out INpc npc)
        {
            if (npcId != null && _instances.TryGetValue(npcId, out var inst))
            {
                npc = inst;
                return true;
            }
            npc = null;
            return false;
        }

        // ----- Lifecycle ---------------------------------------------------

        /// <summary>
        /// Activate the NPC for <paramref name="definition"/>. Fresh
        /// instance on the first call; reactivation (with stock + offer
        /// counter refresh) on subsequent Spawn-after-Despawn calls.
        /// Affinity memory is preserved across the cycle.
        /// </summary>
        public INpc Spawn(NpcDefinition definition, long timestampTicks)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));

            NpcInstance instance;
            if (_instances.TryGetValue(definition.Id, out instance))
            {
                if (instance.Definition != definition)
                    throw new InvalidOperationException(
                        "NpcRuntime already tracks id '" + definition.Id +
                        "' against a different NpcDefinition instance");

                if (!instance.IsActive)
                {
                    instance.Respawn(timestampTicks);
                    _bus?.Publish(new NpcSpawned(instance.NpcId, timestampTicks));
                }
                return instance;
            }

            instance = new NpcInstance(definition, timestampTicks);
            _instances[definition.Id] = instance;
            _bus?.Publish(new NpcSpawned(instance.NpcId, timestampTicks));
            return instance;
        }

        /// <summary>
        /// Deactivate the NPC. State (inventory snapshot + remaining
        /// offers) is dropped; affinity is preserved. No-op if the id
        /// is unknown or already inactive.
        /// </summary>
        public bool Despawn(string npcId, long timestampTicks)
        {
            if (npcId == null) return false;
            if (!_instances.TryGetValue(npcId, out var inst)) return false;
            if (!inst.IsActive) return false;

            inst.Despawn();
            _bus?.Publish(new NpcDespawned(npcId, timestampTicks));
            return true;
        }

        // ----- Affinity ----------------------------------------------------

        /// <summary>Affinity for (visitor, NPC); returns <see cref="NpcAffinity.Neutral"/> if no interaction has ever been recorded.</summary>
        public NpcAffinity EvaluateAffinity(string npcId, string visitorId)
        {
            if (npcId == null || visitorId == null) return NpcAffinity.Neutral;
            if (_affinity.TryGetValue(visitorId, out var byNpc)
                && byNpc.TryGetValue(npcId, out var v))
                return v;
            return NpcAffinity.Neutral;
        }

        /// <summary>
        /// Apply one of the spec deltas to the (visitor, NPC) pair and
        /// publish the resulting events.
        ///
        ///   • <see cref="InteractionKind.Trade"/>  → +1
        ///   • <see cref="InteractionKind.Attack"/> → −10
        ///   • <see cref="InteractionKind.Kill"/>   → −50 +
        ///                                        publish <c>NpcKilled</c>,
        ///                                        despawn the instance,
        ///                                        publish <c>NpcDespawned</c>.
        ///
        /// <c>NpcAffinityChanged</c> fires only if the clamp produced an
        /// observable change.
        /// </summary>
        public void RecordInteraction(string npcId, INpcVisitor visitor, InteractionKind kind, long timestampTicks)
        {
            if (npcId == null) throw new ArgumentNullException(nameof(npcId));
            if (visitor == null) throw new ArgumentNullException(nameof(visitor));
            if (string.IsNullOrEmpty(visitor.VisitorId))
                throw new ArgumentException("visitor.VisitorId must be a non-empty string", nameof(visitor));

            NpcAffinity prev = EvaluateAffinity(npcId, visitor.VisitorId);
            NpcAffinity next;
            switch (kind)
            {
                case InteractionKind.Trade:  next = prev.AddTradeGain();     break;
                case InteractionKind.Attack: next = prev.AddAttackPenalty(); break;
                case InteractionKind.Kill:   next = prev.AddKillPenalty();   break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), "unknown InteractionKind: " + kind);
            }

            SetAffinity(visitor.VisitorId, npcId, next);

            if (next.Value != prev.Value)
                _bus?.Publish(new NpcAffinityChanged(npcId, visitor.VisitorId, prev.Value, next.Value, kind, timestampTicks));

            if (kind == InteractionKind.Kill)
            {
                _bus?.Publish(new NpcKilled(npcId, visitor.VisitorId, timestampTicks));
                if (_instances.TryGetValue(npcId, out var inst) && inst.IsActive)
                {
                    inst.Despawn();
                    _bus?.Publish(new NpcDespawned(npcId, timestampTicks));
                }
            }
        }

        // ----- Trade -------------------------------------------------------

        /// <summary>
        /// Execute one trade against the NPC's catalogue. Returns an
        /// <see cref="NpcTrade"/> describing the outcome — on failure
        /// the runtime mutates nothing and emits no events; on success
        /// the NPC's inventory + remaining counters update, the
        /// (visitor, NPC) affinity increases by 1 (clamped), and the
        /// <c>NpcTraded</c> + (optionally) <c>NpcAffinityChanged</c>
        /// events are published in that order.
        /// </summary>
        public NpcTrade Trade(string npcId, INpcVisitor visitor, string offerId, int quantity, long timestampTicks)
        {
            if (npcId == null)   throw new ArgumentNullException(nameof(npcId));
            if (visitor == null) throw new ArgumentNullException(nameof(visitor));
            if (offerId == null) throw new ArgumentNullException(nameof(offerId));
            if (string.IsNullOrEmpty(visitor.VisitorId))
                throw new ArgumentException("visitor.VisitorId must be a non-empty string", nameof(visitor));

            string visitorId = visitor.VisitorId;

            if (!_instances.TryGetValue(npcId, out var inst))
                return NpcTrade.Failure(TradeFailure.NpcNotFound,  npcId, visitorId, offerId, quantity, timestampTicks);
            if (!inst.IsActive)
                return NpcTrade.Failure(TradeFailure.NpcDespawned, npcId, visitorId, offerId, quantity, timestampTicks);
            if (!inst.Definition.TryGetOffer(offerId, out var offer))
                return NpcTrade.Failure(TradeFailure.OfferNotFound, npcId, visitorId, offerId, quantity, timestampTicks);
            if (quantity <= 0)
                return NpcTrade.Failure(TradeFailure.InvalidQuantity, npcId, visitorId, offerId, quantity, timestampTicks);

            int remaining = inst.RemainingOf(offerId);
            if (remaining < quantity)
                return NpcTrade.Failure(TradeFailure.InsufficientOffer, npcId, visitorId, offerId, quantity, timestampTicks);

            // For Sell-offers (NPC sells), NPC must actually have the item in stock.
            if (offer.Kind == OfferKind.Sell)
            {
                int stock = inst.Inventory.Count(offer.ItemId);
                if (stock < quantity)
                    return NpcTrade.Failure(TradeFailure.InsufficientStock, npcId, visitorId, offerId, quantity, timestampTicks);
            }

            NpcAffinity prevAffinity = EvaluateAffinity(npcId, visitorId);
            int pricePerUnit = offer.Kind == OfferKind.Sell
                ? _resolver.PriceForVisitorBuys (offer.BasePrice, prevAffinity)
                : _resolver.PriceForVisitorSells(offer.BasePrice, prevAffinity);

            // Commit:
            bool ok = inst.ConsumeOffer(offerId, quantity);
            if (!ok)
                return NpcTrade.Failure(TradeFailure.InsufficientOffer, npcId, visitorId, offerId, quantity, timestampTicks);

            if (offer.Kind == OfferKind.Sell)
            {
                if (!inst.Inventory.Remove(offer.ItemId, quantity))
                    return NpcTrade.Failure(TradeFailure.InsufficientStock, npcId, visitorId, offerId, quantity, timestampTicks);
            }
            else
            {
                inst.Inventory.Add(offer.ItemId, quantity);
            }

            NpcAffinity nextAffinity = prevAffinity.AddTradeGain();
            SetAffinity(visitorId, npcId, nextAffinity);

            var trade = NpcTrade.SuccessFor(
                npcId, visitorId, offerId, offer.ItemId, offer.Kind,
                quantity:        quantity,
                pricePerUnit:    pricePerUnit,
                affinityBefore:  prevAffinity.Value,
                affinityAfter:   nextAffinity.Value,
                timestampTicks:  timestampTicks);

            _bus?.Publish(new NpcTraded(trade));
            if (nextAffinity.Value != prevAffinity.Value)
                _bus?.Publish(new NpcAffinityChanged(npcId, visitorId, prevAffinity.Value, nextAffinity.Value, InteractionKind.Trade, timestampTicks));
            return trade;
        }

        // ----- Snapshot ----------------------------------------------------

        /// <summary>Defensive deep-copy of the live state — safe to retain or mutate without affecting the runtime.</summary>
        public NpcSnapshot Snapshot(long timestampTicks)
        {
            var known      = new List<string>(_instances.Count);
            var activeSet  = new HashSet<string>(StringComparer.Ordinal);
            var stockOut   = new Dictionary<string, IReadOnlyDictionary<string,int>>(_instances.Count, StringComparer.Ordinal);
            var offersOut  = new Dictionary<string, IReadOnlyDictionary<string,int>>(_instances.Count, StringComparer.Ordinal);

            foreach (var kv in _instances)
            {
                NpcInstance inst = kv.Value;
                known.Add(inst.NpcId);
                if (inst.IsActive) activeSet.Add(inst.NpcId);

                stockOut [inst.NpcId] = inst.Inventory.SnapshotCopy();

                var offerCopy = new Dictionary<string, int>(inst.RemainingByOffer.Count, StringComparer.Ordinal);
                foreach (var ok in inst.RemainingByOffer) offerCopy[ok.Key] = ok.Value;
                offersOut[inst.NpcId] = offerCopy;
            }

            var affinitiesOut = new Dictionary<string, IReadOnlyDictionary<string,int>>(_affinity.Count, StringComparer.Ordinal);
            foreach (var perVisitor in _affinity)
            {
                var copy = new Dictionary<string, int>(perVisitor.Value.Count, StringComparer.Ordinal);
                foreach (var kv in perVisitor.Value) copy[kv.Key] = kv.Value.Value;
                affinitiesOut[perVisitor.Key] = copy;
            }

            return new NpcSnapshot(
                knownNpcIds:          known,
                activeSet:            activeSet,
                stockByNpc:           stockOut,
                offersRemainingByNpc: offersOut,
                affinitiesByVisitor:  affinitiesOut,
                timestampTicks:       timestampTicks);
        }

        // ----- internal ----------------------------------------------------

        private void SetAffinity(string visitorId, string npcId, NpcAffinity value)
        {
            if (!_affinity.TryGetValue(visitorId, out var byNpc))
            {
                byNpc = new Dictionary<string, NpcAffinity>(StringComparer.Ordinal);
                _affinity[visitorId] = byNpc;
            }
            byNpc[npcId] = value;
        }
    }
}
