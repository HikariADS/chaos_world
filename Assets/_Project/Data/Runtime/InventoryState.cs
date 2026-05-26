using System;
using System.Collections.Generic;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// Item inventory. Slots are exposed as an <see cref="IReadOnlyList{T}"/>
    /// so callers cannot mutate it; "modifications" produce a new
    /// <see cref="InventoryState"/> via <see cref="With"/>.
    /// Schema versioning lives in the Save module.
    /// </summary>
    [Serializable]
    public sealed class InventoryState
    {
        public int                       Capacity { get; }
        public int                       Currency { get; }
        public IReadOnlyList<InventoryEntry> Slots { get; }

        public InventoryState(
            int                       capacity = 0,
            int                       currency = 0,
            IReadOnlyList<InventoryEntry> slots = null)
        {
            Capacity = capacity;
            Currency = currency;
            Slots    = slots ?? Array.Empty<InventoryEntry>();
        }

        public static readonly InventoryState Empty = new InventoryState();

        public InventoryState With(
            int?                          capacity = null,
            int?                          currency = null,
            IReadOnlyList<InventoryEntry> slots    = null)
            => new InventoryState(
                capacity ?? Capacity,
                currency ?? Currency,
                slots    ?? Slots);

        public override string ToString()
            => "Inventory(cap=" + Capacity + ", currency=" + Currency +
               ", slots=" + Slots.Count + ")";

        /// <summary>One inventory slot. Pure value type.</summary>
        [Serializable]
        public readonly struct InventoryEntry : IEquatable<InventoryEntry>
        {
            public readonly string ItemId;
            public readonly int    Quantity;

            public InventoryEntry(string itemId, int quantity)
            {
                ItemId   = itemId ?? string.Empty;
                Quantity = quantity < 0 ? 0 : quantity;
            }

            public bool Equals(InventoryEntry other)
                => Quantity == other.Quantity && string.Equals(ItemId, other.ItemId, StringComparison.Ordinal);

            public override bool Equals(object obj) => obj is InventoryEntry e && Equals(e);
            public override int GetHashCode()
            {
                unchecked
                {
                    return ((ItemId == null ? 0 : ItemId.GetHashCode()) * 397) ^ Quantity;
                }
            }
            public override string ToString() => ItemId + "x" + Quantity;
        }
    }
}
