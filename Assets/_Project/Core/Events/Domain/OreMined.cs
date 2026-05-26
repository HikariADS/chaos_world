using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct OreMined : IEvent
    {
        public readonly string OreId;
        public readonly int    Amount;
        public readonly float  AtX;
        public readonly float  AtY;

        public OreMined(string oreId, int amount, float atX, float atY)
        {
            OreId  = oreId ?? string.Empty;
            Amount = amount;
            AtX    = atX;
            AtY    = atY;
        }

        public override string ToString()
            => "OreMined(oreId=" + OreId + ", amount=" + Amount + ", at=(" + AtX + "," + AtY + "))";
    }
}
