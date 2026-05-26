using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.NPC.Events
{
    /// <summary>
    /// Published whenever an NPC is deactivated, whether through an
    /// explicit <see cref="NpcRuntime.Despawn"/> call or as part of
    /// the kill path inside <see cref="NpcRuntime.RecordInteraction"/>.
    /// </summary>
    public readonly struct NpcDespawned : IEvent
    {
        public readonly string NpcId;
        public readonly long   TimestampTicks;

        public NpcDespawned(string npcId, long timestampTicks)
        {
            NpcId          = npcId ?? string.Empty;
            TimestampTicks = timestampTicks;
        }
    }
}
