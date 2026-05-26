using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Combat.Events
{
    /// <summary>
    /// Published per successful (non-iframed, non-parried) hit. Distinct
    /// from <c>DamageDealt</c>: this fires for hits that actually
    /// connected; <c>DamageDealt</c> records the damage amount and crit
    /// flag. Subscribers that want "did the swing land?" listen for this;
    /// subscribers that want "how much damage was dealt?" listen for
    /// <c>DamageDealt</c>.
    /// </summary>
    [Serializable]
    public readonly struct HitConfirmed : IEvent
    {
        public readonly string AttackerId;
        public readonly string TargetId;
        public readonly string AttackId;
        public readonly int    FinalDamage;
        public readonly bool   IsCritical;
        public readonly long   TimestampTicks;

        public HitConfirmed(
            string attackerId,
            string targetId,
            string attackId,
            int    finalDamage,
            bool   isCritical,
            long   timestampTicks)
        {
            AttackerId     = attackerId ?? string.Empty;
            TargetId       = targetId   ?? string.Empty;
            AttackId       = attackId   ?? string.Empty;
            FinalDamage    = finalDamage;
            IsCritical     = isCritical;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "HitConfirmed(" + AttackerId + "→" + TargetId +
               " " + AttackId + " dmg=" + FinalDamage +
               (IsCritical ? " crit" : "") + " @" + TimestampTicks + ")";
    }
}
