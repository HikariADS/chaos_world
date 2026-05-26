using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Combat.Events
{
    /// <summary>
    /// Published when a hit drops a target's health to 0. Distinct from
    /// Core's <c>EnemyKilled</c> because <see cref="IDamageable"/> is
    /// faction-agnostic — combat doesn't know whether the downed entity is
    /// an enemy, NPC, or the player. A higher-level system can subscribe
    /// to this and republish a more specific event (EnemyKilled / PlayerDied
    /// / etc.).
    /// </summary>
    [Serializable]
    public readonly struct TargetDowned : IEvent
    {
        public readonly string TargetId;
        public readonly string KillerId;
        public readonly string AttackId;
        public readonly long   TimestampTicks;

        public TargetDowned(string targetId, string killerId, string attackId, long timestampTicks)
        {
            TargetId       = targetId ?? string.Empty;
            KillerId       = killerId ?? string.Empty;
            AttackId       = attackId ?? string.Empty;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "TargetDowned(" + TargetId + " by " + KillerId +
               " via " + AttackId + " @" + TimestampTicks + ")";
    }
}
