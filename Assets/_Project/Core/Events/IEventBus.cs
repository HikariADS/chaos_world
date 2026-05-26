using System;

namespace ChaosWorld.Core.Events
{
    /// <summary>
    /// Contract for the typed event bus. Lives in Core so publishers and
    /// subscribers can depend on the abstraction without referencing the
    /// concrete implementation (which lives in ChaosWorld.Infrastructure.Event).
    ///
    /// Semantics:
    ///   - <c>Publish</c> dispatches synchronously on the calling thread.
    ///   - The bus is NOT thread-safe; treat it as single-threaded.
    ///   - Subscribing or unsubscribing from inside a handler is safe:
    ///     the change takes effect once the current dispatch completes.
    /// </summary>
    public interface IEventBus
    {
        /// <summary>Subscribe a method handler. Returns a detach token.</summary>
        SubscriptionToken Subscribe<T>(Action<T> handler) where T : struct, IEvent;

        /// <summary>Subscribe an object handler. Returns a detach token.</summary>
        SubscriptionToken Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent;

        /// <summary>
        /// Detach the subscription identified by <paramref name="token"/>.
        /// Returns true if a subscription was removed, false otherwise
        /// (already unsubscribed, or a forged / default token).
        /// </summary>
        bool Unsubscribe(SubscriptionToken token);

        /// <summary>
        /// Dispatch <paramref name="evt"/> to every current subscriber of
        /// type <typeparamref name="T"/>. No-op if there are no subscribers.
        /// </summary>
        void Publish<T>(in T evt) where T : struct, IEvent;
    }
}
