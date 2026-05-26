using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.NPC.Events
{
    /// <summary>
    /// Published whenever a <see cref="NpcAffinity"/> value changes —
    /// either by a successful trade (+1), a recorded attack (−10), or
    /// the killing blow (−50). The values are post-clamp; if a clamp
    /// produced no observable change (e.g., a trade gain on an NPC
    /// already at +100), the event is suppressed.
    /// </summary>
    public readonly struct NpcAffinityChanged : IEvent
    {
        public readonly string          NpcId;
        public readonly string          VisitorId;
        public readonly int             Previous;
        public readonly int             Current;
        public readonly InteractionKind Reason;
        public readonly long            TimestampTicks;

        public NpcAffinityChanged(
            string          npcId,
            string          visitorId,
            int             previous,
            int             current,
            InteractionKind reason,
            long            timestampTicks)
        {
            NpcId          = npcId     ?? string.Empty;
            VisitorId      = visitorId ?? string.Empty;
            Previous       = previous;
            Current        = current;
            Reason         = reason;
            TimestampTicks = timestampTicks;
        }
    }
}
