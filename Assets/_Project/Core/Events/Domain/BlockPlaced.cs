using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct BlockPlaced : IEvent
    {
        public readonly string BlockId;
        public readonly int    AtX;
        public readonly int    AtY;
        public readonly string PlacerId;

        public BlockPlaced(string blockId, int atX, int atY, string placerId)
        {
            BlockId  = blockId  ?? string.Empty;
            AtX      = atX;
            AtY      = atY;
            PlacerId = placerId ?? string.Empty;
        }

        public override string ToString()
            => "BlockPlaced(blockId=" + BlockId + ", at=(" + AtX + "," + AtY + "), placer=" + PlacerId + ")";
    }
}
