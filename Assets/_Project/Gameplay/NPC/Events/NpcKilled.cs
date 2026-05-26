using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.NPC.Events
{
    /// <summary>
    /// Published when <see cref="NpcRuntime.RecordInteraction"/> is
    /// called with <see cref="InteractionKind.Kill"/>. Bootstrap is
    /// expected to subscribe to this event and forward it to the
    /// Ecology module as an <c>EcologyKind.NpcKilled</c> record — this
    /// is how the spec's "NPC killed → lower appearance" effect is
    /// honoured without the NPC module knowing about Ecology types.
    /// </summary>
    public readonly struct NpcKilled : IEvent
    {
        public readonly string NpcId;
        public readonly string VisitorId;
        public readonly long   TimestampTicks;

        public NpcKilled(string npcId, string visitorId, long timestampTicks)
        {
            NpcId          = npcId     ?? string.Empty;
            VisitorId      = visitorId ?? string.Empty;
            TimestampTicks = timestampTicks;
        }
    }
}
