namespace ChaosWorld.Core.Events
{
    /// <summary>
    /// Typed event handler. Receives the event by readonly reference
    /// (<c>in T</c>) so large event structs do not need to be copied.
    ///
    /// Implementations must be side-effect-aware only — no static state,
    /// no Unity object references, no allocations on the hot path.
    /// </summary>
    public interface IEventHandler<T> where T : struct, IEvent
    {
        void Handle(in T evt);
    }
}
