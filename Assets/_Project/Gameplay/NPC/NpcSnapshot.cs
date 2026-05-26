using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Defensive, deep-copied, read-only view of <see cref="NpcRuntime"/>
    /// state at a point in time. Includes every NPC the runtime has
    /// ever spawned (active and despawned) so the "world remembers"
    /// behaviour can be inspected.
    ///
    /// All maps are independent copies of the runtime's live structures.
    /// Holding a snapshot will not pin the runtime; mutating the
    /// snapshot will not affect the runtime.
    /// </summary>
    public readonly struct NpcSnapshot
    {
        public readonly IReadOnlyList<string>                                       KnownNpcIds;
        private readonly HashSet<string>                                            _activeSet;

        public readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string,int>> StockByNpc;            // npcId  → itemId  → count
        public readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string,int>> OffersRemainingByNpc;  // npcId  → offerId → remaining
        public readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string,int>> AffinitiesByVisitor;   // visitorId → npcId → affinity

        public readonly long TimestampTicks;

        internal NpcSnapshot(
            IReadOnlyList<string>                                         knownNpcIds,
            HashSet<string>                                               activeSet,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string,int>>  stockByNpc,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string,int>>  offersRemainingByNpc,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string,int>>  affinitiesByVisitor,
            long                                                          timestampTicks)
        {
            KnownNpcIds          = knownNpcIds          ?? throw new ArgumentNullException(nameof(knownNpcIds));
            _activeSet           = activeSet            ?? throw new ArgumentNullException(nameof(activeSet));
            StockByNpc           = stockByNpc           ?? throw new ArgumentNullException(nameof(stockByNpc));
            OffersRemainingByNpc = offersRemainingByNpc ?? throw new ArgumentNullException(nameof(offersRemainingByNpc));
            AffinitiesByVisitor  = affinitiesByVisitor  ?? throw new ArgumentNullException(nameof(affinitiesByVisitor));
            TimestampTicks       = timestampTicks;
        }

        public int ActiveNpcCount => _activeSet?.Count ?? 0;
        public int KnownNpcCount  => KnownNpcIds?.Count ?? 0;

        public bool IsActive(string npcId)
            => npcId != null && _activeSet != null && _activeSet.Contains(npcId);

        public int Stock(string npcId, string itemId)
        {
            if (npcId == null || itemId == null) return 0;
            if (StockByNpc != null
                && StockByNpc.TryGetValue(npcId, out var stock)
                && stock != null
                && stock.TryGetValue(itemId, out var v))
                return v;
            return 0;
        }

        public int RemainingOffer(string npcId, string offerId)
        {
            if (npcId == null || offerId == null) return 0;
            if (OffersRemainingByNpc != null
                && OffersRemainingByNpc.TryGetValue(npcId, out var rem)
                && rem != null
                && rem.TryGetValue(offerId, out var v))
                return v;
            return 0;
        }

        /// <summary>Affinity for (visitor, npc); returns 0 if no interaction has ever been recorded.</summary>
        public int Affinity(string visitorId, string npcId)
        {
            if (visitorId == null || npcId == null) return 0;
            if (AffinitiesByVisitor != null
                && AffinitiesByVisitor.TryGetValue(visitorId, out var byNpc)
                && byNpc != null
                && byNpc.TryGetValue(npcId, out var v))
                return v;
            return 0;
        }
    }
}
