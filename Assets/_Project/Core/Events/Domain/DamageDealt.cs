using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct DamageDealt : IEvent
    {
        public readonly string AttackerId;
        public readonly string TargetId;
        public readonly int    Amount;
        public readonly bool   Critical;

        public DamageDealt(string attackerId, string targetId, int amount, bool critical)
        {
            AttackerId = attackerId ?? string.Empty;
            TargetId   = targetId   ?? string.Empty;
            Amount     = amount;
            Critical   = critical;
        }

        public override string ToString()
            => "DamageDealt(attacker=" + AttackerId + ", target=" + TargetId +
               ", amount=" + Amount + ", crit=" + Critical + ")";
    }
}
