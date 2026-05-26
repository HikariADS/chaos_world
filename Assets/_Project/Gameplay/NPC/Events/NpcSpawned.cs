using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.NPC.Events
{
    /// <summary>
    /// Published whenever <see cref="NpcRuntime.Spawn"/> activates an
    /// NPC (either fresh or after a Despawn/Spawn cycle). Carries the
    /// stable NPC id and the tick the runtime was at.
    ///
    /// Optional — the runtime only publishes if an
    /// <see cref="IEventBus"/> was supplied at construction.
    /// </summary>
    public readonly struct NpcSpawned : IEvent
    {
        public readonly string NpcId;
        public readonly long   TimestampTicks;

        public NpcSpawned(string npcId, long timestampTicks)
        {
            NpcId          = npcId ?? string.Empty;
            TimestampTicks = timestampTicks;
        }
    }
}
