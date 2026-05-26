using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct DamageTaken : IEvent
    {
        public readonly string VictimId;
        public readonly string SourceId;
        public readonly int    Amount;
        public readonly int    RemainingHealth;

        public DamageTaken(string victimId, string sourceId, int amount, int remainingHealth)
        {
            VictimId        = victimId ?? string.Empty;
            SourceId        = sourceId ?? string.Empty;
            Amount          = amount;
            RemainingHealth = remainingHealth;
        }

        public override string ToString()
            => "DamageTaken(victim=" + VictimId + ", source=" + SourceId +
               ", amount=" + Amount + ", remaining=" + RemainingHealth + ")";
    }
}
