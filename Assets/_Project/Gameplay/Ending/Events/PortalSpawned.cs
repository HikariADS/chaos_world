using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Ending.Events
{
    /// <summary>
    /// Published the one time <see cref="EndingRuntime.SpawnPortal"/>
    /// actually instantiates a portal (subsequent calls while a portal
    /// exists are no-ops and emit nothing — spec: "spawn once").
    /// </summary>
    public readonly struct PortalSpawned : IEvent
    {
        public readonly string          PortalId;
        public readonly EndingCondition Condition;
        public readonly long            SpawnedAtTicks;

        public PortalSpawned(string portalId, EndingCondition condition, long spawnedAtTicks)
        {
            PortalId       = portalId ?? string.Empty;
            Condition      = condition;
            SpawnedAtTicks = spawnedAtTicks;
        }
    }
}
