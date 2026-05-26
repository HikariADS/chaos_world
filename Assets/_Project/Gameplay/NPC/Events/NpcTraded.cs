using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.NPC.Events
{
    /// <summary>
    /// Published on every successful <see cref="NpcRuntime.Trade"/>.
    /// Carries the complete <see cref="NpcTrade"/> record so subscribers
    /// (Bootstrap) can settle the visitor side — deduct/add currency,
    /// add/remove the traded item from player state — without
    /// re-querying the NPC module.
    /// </summary>
    public readonly struct NpcTraded : IEvent
    {
        public readonly NpcTrade Trade;

        public NpcTraded(NpcTrade trade)
        {
            Trade = trade;
        }
    }
}
