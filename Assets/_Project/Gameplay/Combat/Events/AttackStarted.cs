using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Combat.Events
{
    /// <summary>
    /// Published the instant <see cref="CombatRuntime.BeginAttack"/>
    /// succeeds — before the windup elapses, before any hit resolves.
    ///
    /// Lives in <c>Gameplay.Combat.Events</c> (not <c>Core.Events.Domain</c>)
    /// because this event is purely a combat-runtime signal; cross-cutting
    /// events (damage, parry, dash, kill) reuse the Core types.
    /// </summary>
    [Serializable]
    public readonly struct AttackStarted : IEvent
    {
        public readonly string AttackerId;
        public readonly string AttackId;
        public readonly long   TimestampTicks;

        public AttackStarted(string attackerId, string attackId, long timestampTicks)
        {
            AttackerId     = attackerId ?? string.Empty;
            AttackId       = attackId   ?? string.Empty;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "AttackStarted(" + AttackerId + " " + AttackId + " @" + TimestampTicks + ")";
    }
}
