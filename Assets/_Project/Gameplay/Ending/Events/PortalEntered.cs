using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Ending.Events
{
    /// <summary>
    /// Published the one time the portal is interacted with. Repeated
    /// interactions emit nothing (spec: "ignore repeated interaction").
    /// </summary>
    public readonly struct PortalEntered : IEvent
    {
        public readonly string PortalId;
        public readonly string TargetId;
        public readonly long   EnteredAtTicks;

        public PortalEntered(string portalId, string targetId, long enteredAtTicks)
        {
            PortalId       = portalId ?? string.Empty;
            TargetId       = targetId ?? string.Empty;
            EnteredAtTicks = enteredAtTicks;
        }
    }
}
