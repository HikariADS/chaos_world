using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Ecology.Events
{
    /// <summary>
    /// Published every time <see cref="EcologyRuntime.Record(EcologyKind, string, long, long)"/>
    /// successfully accumulates pressure. Carries the running per-id
    /// total <em>after</em> the addition, so consumers don't have to
    /// query the runtime to know the new state.
    ///
    /// This event is optional — <see cref="EcologyRuntime"/> only
    /// publishes when an <see cref="IEventBus"/> was supplied at
    /// construction. If no bus is wired in (e.g. headless tests), the
    /// runtime still records but emits nothing.
    /// </summary>
    public readonly struct EcologyRecorded : IEvent
    {
        public readonly EcologyKind Kind;
        public readonly string      CategoryId;
        public readonly long        Amount;
        public readonly long        RunningTotal;
        public readonly long        TimestampTicks;

        public EcologyRecorded(
            EcologyKind kind,
            string      categoryId,
            long        amount,
            long        runningTotal,
            long        timestampTicks)
        {
            Kind           = kind;
            CategoryId     = categoryId ?? string.Empty;
            Amount         = amount;
            RunningTotal   = runningTotal;
            TimestampTicks = timestampTicks;
        }
    }
}
