namespace ChaosWorld.Core.Events
{
    /// <summary>
    /// Marker interface for typed domain events.
    ///
    /// Constrained via <c>where T : struct, IEvent</c> on every API that
    /// touches events, so:
    ///   - publishing never boxes (T is a struct);
    ///   - the JIT generates a specialized dispatch per concrete event type;
    ///   - reflection is never needed to identify the event type.
    ///
    /// Concrete event types live under ChaosWorld.Core.Events.Domain.
    /// </summary>
    public interface IEvent
    {
    }
}
