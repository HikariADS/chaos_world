using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Combat.Events
{
    /// <summary>
    /// Published when an entity gains invincibility frames — typically as a
    /// side-effect of <see cref="CombatRuntime.BeginDash"/> or
    /// <see cref="CombatRuntime.GrantIframes"/>. Tags the source so
    /// telemetry can attribute dash-iframes vs parry-iframes vs scripted
    /// invulnerability.
    /// </summary>
    [Serializable]
    public readonly struct IframesGranted : IEvent
    {
        public readonly string ActorId;
        public readonly long   UntilTicks;
        public readonly string SourceTag;

        public IframesGranted(string actorId, long untilTicks, string sourceTag)
        {
            ActorId    = actorId   ?? string.Empty;
            UntilTicks = untilTicks;
            SourceTag  = sourceTag ?? string.Empty;
        }

        public override string ToString()
            => "IframesGranted(" + ActorId + " until=" + UntilTicks +
               " src=" + SourceTag + ")";
    }
}
