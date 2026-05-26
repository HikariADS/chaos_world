using System;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Categorical reason a <see cref="NpcRuntime.Trade"/> attempt
    /// failed (or <see cref="None"/> on success). The runtime returns
    /// an <see cref="NpcTrade"/> with one of these set; it never throws
    /// for "normal" failures (NPC missing, offer missing, out of stock,
    /// bad quantity). Throwing is reserved for argument-validation bugs.
    /// </summary>
    public enum TradeFailure
    {
        None              = 0,
        NpcNotFound       = 1,
        NpcDespawned      = 2,
        OfferNotFound     = 3,
        InvalidQuantity   = 4,
        InsufficientOffer = 5,
        InsufficientStock = 6,
    }

    /// <summary>
    /// Immutable record of a single completed (or attempted) trade.
    /// Used both as the return value of <see cref="NpcRuntime.Trade"/>
    /// and as the payload of the <c>NpcTraded</c> event so subscribers
    /// can apply the visitor-side effects (currency, player inventory)
    /// without re-querying NPC state.
    /// </summary>
    [Serializable]
    public readonly struct NpcTrade : IEquatable<NpcTrade>
    {
        public readonly bool         Success;
        public readonly TradeFailure FailureReason;

        public readonly string    NpcId;
        public readonly string    VisitorId;
        public readonly string    OfferId;
        public readonly string    ItemId;
        public readonly OfferKind Kind;

        public readonly int  QuantityRequested;
        public readonly int  QuantityTraded;
        public readonly int  PricePerUnit;
        public readonly int  TotalPrice;
        public readonly int  AffinityBefore;
        public readonly int  AffinityAfter;
        public readonly long TimestampTicks;

        private NpcTrade(
            bool         success,
            TradeFailure failure,
            string       npcId,
            string       visitorId,
            string       offerId,
            string       itemId,
            OfferKind    kind,
            int          quantityRequested,
            int          quantityTraded,
            int          pricePerUnit,
            int          totalPrice,
            int          affinityBefore,
            int          affinityAfter,
            long         timestampTicks)
        {
            Success           = success;
            FailureReason     = failure;
            NpcId             = npcId;
            VisitorId         = visitorId;
            OfferId           = offerId;
            ItemId            = itemId;
            Kind              = kind;
            QuantityRequested = quantityRequested;
            QuantityTraded    = quantityTraded;
            PricePerUnit      = pricePerUnit;
            TotalPrice        = totalPrice;
            AffinityBefore    = affinityBefore;
            AffinityAfter     = affinityAfter;
            TimestampTicks    = timestampTicks;
        }

        public static NpcTrade SuccessFor(
            string    npcId,
            string    visitorId,
            string    offerId,
            string    itemId,
            OfferKind kind,
            int       quantity,
            int       pricePerUnit,
            int       affinityBefore,
            int       affinityAfter,
            long      timestampTicks)
            => new NpcTrade(
                success: true,
                failure: TradeFailure.None,
                npcId, visitorId, offerId, itemId, kind,
                quantityRequested: quantity,
                quantityTraded:    quantity,
                pricePerUnit:      pricePerUnit,
                totalPrice:        pricePerUnit * quantity,
                affinityBefore:    affinityBefore,
                affinityAfter:     affinityAfter,
                timestampTicks:    timestampTicks);

        public static NpcTrade Failure(
            TradeFailure reason,
            string       npcId,
            string       visitorId,
            string       offerId,
            int          quantityRequested,
            long         timestampTicks)
            => new NpcTrade(
                success: false,
                failure: reason,
                npcId, visitorId, offerId,
                itemId: null,
                kind:   default,
                quantityRequested: quantityRequested,
                quantityTraded:    0,
                pricePerUnit:      0,
                totalPrice:        0,
                affinityBefore:    0,
                affinityAfter:     0,
                timestampTicks:    timestampTicks);

        public bool Equals(NpcTrade other)
            => Success           == other.Success           &&
               FailureReason     == other.FailureReason     &&
               string.Equals(NpcId,     other.NpcId,     StringComparison.Ordinal) &&
               string.Equals(VisitorId, other.VisitorId, StringComparison.Ordinal) &&
               string.Equals(OfferId,   other.OfferId,   StringComparison.Ordinal) &&
               string.Equals(ItemId,    other.ItemId,    StringComparison.Ordinal) &&
               Kind              == other.Kind              &&
               QuantityRequested == other.QuantityRequested &&
               QuantityTraded    == other.QuantityTraded    &&
               PricePerUnit      == other.PricePerUnit      &&
               TotalPrice        == other.TotalPrice        &&
               AffinityBefore    == other.AffinityBefore    &&
               AffinityAfter     == other.AffinityAfter     &&
               TimestampTicks    == other.TimestampTicks;

        public override bool Equals(object obj) => obj is NpcTrade t && Equals(t);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Success ? 1 : 0;
                h = (h * 397) ^ (int)FailureReason;
                h = (h * 397) ^ (NpcId     != null ? StringComparer.Ordinal.GetHashCode(NpcId)     : 0);
                h = (h * 397) ^ (VisitorId != null ? StringComparer.Ordinal.GetHashCode(VisitorId) : 0);
                h = (h * 397) ^ (OfferId   != null ? StringComparer.Ordinal.GetHashCode(OfferId)   : 0);
                h = (h * 397) ^ (ItemId    != null ? StringComparer.Ordinal.GetHashCode(ItemId)    : 0);
                h = (h * 397) ^ (int)Kind;
                h = (h * 397) ^ QuantityTraded;
                h = (h * 397) ^ TotalPrice;
                h = (h * 397) ^ AffinityAfter;
                h = (h * 397) ^ TimestampTicks.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => Success
                ? "Trade(OK " + Kind + " " + ItemId + " ×" + QuantityTraded + " @" + PricePerUnit +
                  " aff " + AffinityBefore + "→" + AffinityAfter + ")"
                : "Trade(FAIL " + FailureReason + " " + NpcId + " " + OfferId + ")";
    }
}
