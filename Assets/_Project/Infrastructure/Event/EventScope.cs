using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Infrastructure.Event
{
    /// <summary>
    /// IDisposable grouping of subscriptions on a single bus.
    ///
    /// Subscribers (UI screens, gameplay services, etc.) typically own one
    /// EventScope and register their handlers through it; disposing the
    /// scope detaches every subscription it created in one call.
    /// </summary>
    public sealed class EventScope : IDisposable
    {
        private readonly IEventBus              _bus;
        private readonly List<SubscriptionToken> _tokens = new List<SubscriptionToken>();
        private bool _disposed;

        public EventScope(IEventBus bus)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
        }

        public bool IsDisposed       => _disposed;
        public int  SubscriptionCount => _tokens.Count;

        public SubscriptionToken Subscribe<T>(Action<T> handler) where T : struct, IEvent
        {
            ThrowIfDisposed();
            var token = _bus.Subscribe(handler);
            _tokens.Add(token);
            return token;
        }

        public SubscriptionToken Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent
        {
            ThrowIfDisposed();
            var token = _bus.Subscribe(handler);
            _tokens.Add(token);
            return token;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            for (int i = 0; i < _tokens.Count; i++) _bus.Unsubscribe(_tokens[i]);
            _tokens.Clear();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(EventScope));
        }
    }
}
