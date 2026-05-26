using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Combat.Events
{
    /// <summary>
    /// Published when an attack finishes (transitions to
    /// <see cref="AttackPhase.Done"/>) or is cancelled. Carries no hit
    /// count — the combat module deliberately keeps no telemetry on the
    /// attack runtime. A downstream system that needs counts subscribes
    /// to <c>HitConfirmed</c> and aggregates them itself.
    /// </summary>
    [Serializable]
    public readonly struct AttackEnded : IEvent
    {
        public readonly string AttackerId;
        public readonly string AttackId;
        public readonly bool   Cancelled;
        public readonly long   TimestampTicks;

        public AttackEnded(
            string attackerId,
            string attackId,
            bool   cancelled,
            long   timestampTicks)
        {
            AttackerId     = attackerId ?? string.Empty;
            AttackId       = attackId   ?? string.Empty;
            Cancelled      = cancelled;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "AttackEnded(" + AttackerId + " " + AttackId +
               (Cancelled ? " cancelled" : "") +
               " @" + TimestampTicks + ")";
    }
}
