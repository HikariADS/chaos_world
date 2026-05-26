using System;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// One authored offer on an NPC's menu — either a "<see cref="OfferKind.Sell"/>"
    /// (NPC sells to visitor) or "<see cref="OfferKind.Buy"/>" (NPC buys
    /// from visitor) entry. Offers are immutable after construction;
    /// runtime state (how many uses are left this spawn) lives on the
    /// per-instance counters owned by <see cref="NpcRuntime"/> and is
    /// refreshed on every Spawn.
    ///
    /// Item identity crosses the sibling boundary as a bare string
    /// (<see cref="ItemId"/>). The NPC module does not know what items
    /// are — that's a Bootstrap / future-Items concern.
    /// </summary>
    [Serializable]
    public readonly struct NpcOffer : IEquatable<NpcOffer>
    {
        public readonly string    OfferId;
        public readonly OfferKind Kind;
        public readonly string    ItemId;
        public readonly int       BasePrice;
        public readonly int       MaxCount;

        public NpcOffer(string offerId, OfferKind kind, string itemId, int basePrice, int maxCount)
        {
            if (string.IsNullOrEmpty(offerId)) throw new ArgumentException("offerId required", nameof(offerId));
            if (string.IsNullOrEmpty(itemId))  throw new ArgumentException("itemId required",  nameof(itemId));
            if (basePrice < 0)                  throw new ArgumentOutOfRangeException(nameof(basePrice), "basePrice must be non-negative");
            if (maxCount  < 0)                  throw new ArgumentOutOfRangeException(nameof(maxCount),  "maxCount must be non-negative");

            OfferId   = offerId;
            Kind      = kind;
            ItemId    = itemId;
            BasePrice = basePrice;
            MaxCount  = maxCount;
        }

        public bool Equals(NpcOffer other)
            => string.Equals(OfferId, other.OfferId, StringComparison.Ordinal) &&
               Kind      == other.Kind      &&
               string.Equals(ItemId, other.ItemId, StringComparison.Ordinal) &&
               BasePrice == other.BasePrice &&
               MaxCount  == other.MaxCount;

        public override bool Equals(object obj) => obj is NpcOffer o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = OfferId != null ? StringComparer.Ordinal.GetHashCode(OfferId) : 0;
                h = (h * 397) ^ (int)Kind;
                h = (h * 397) ^ (ItemId != null ? StringComparer.Ordinal.GetHashCode(ItemId) : 0);
                h = (h * 397) ^ BasePrice;
                h = (h * 397) ^ MaxCount;
                return h;
            }
        }

        public override string ToString()
            => "Offer(" + OfferId + " " + Kind + " " + ItemId + " @" + BasePrice + " ×" + MaxCount + ")";
    }
}
