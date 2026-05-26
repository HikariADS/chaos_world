using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Infrastructure.Event
{
    /// <summary>
    /// Typed event bus.
    ///
    /// Design notes:
    ///   - One typed channel per concrete event type (Dictionary keyed by
    ///     <see cref="Type"/>; <c>typeof(T)</c> is a cached reference, so the
    ///     publish lookup does not allocate).
    ///   - Each channel keeps two parallel lists — one for delegate
    ///     subscribers, one for object subscribers — so the publish loop
    ///     never wraps or boxes the event.
    ///   - Subscribe / Unsubscribe during a Publish are safe: removals
    ///     tombstone the slot and the channel prunes after the current
    ///     dispatch completes.
    ///   - Not thread-safe by contract (the task explicitly waived this).
    /// </summary>
    public sealed class EventBus : IEventBus
    {
        private readonly Dictionary<Type, IChannel> _channels   = new Dictionary<Type, IChannel>();
        private readonly Dictionary<long, IChannel> _tokenIndex = new Dictionary<long, IChannel>();
        private long _nextTokenId;

        public int SubscriberCount<T>() where T : struct, IEvent
        {
            return _channels.TryGetValue(typeof(T), out var ch)
                ? ((Channel<T>)ch).LiveCount
                : 0;
        }

        public SubscriptionToken Subscribe<T>(Action<T> handler) where T : struct, IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            var channel = GetOrCreate<T>();
            var id      = NextId();
            channel.Actions.Add(new ActionEntry<T>(id, handler));
            _tokenIndex[id] = channel;
            return new SubscriptionToken(id);
        }

        public SubscriptionToken Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            var channel = GetOrCreate<T>();
            var id      = NextId();
            channel.Handlers.Add(new HandlerEntry<T>(id, handler));
            _tokenIndex[id] = channel;
            return new SubscriptionToken(id);
        }

        public bool Unsubscribe(SubscriptionToken token)
        {
            if (!token.IsValid) return false;
            if (!_tokenIndex.TryGetValue(token.Id, out var channel)) return false;
            var removed = channel.Tombstone(token.Id);
            _tokenIndex.Remove(token.Id);
            return removed;
        }

        public void Publish<T>(in T evt) where T : struct, IEvent
        {
            if (!_channels.TryGetValue(typeof(T), out var ch)) return;
            ((Channel<T>)ch).Publish(in evt);
        }

        private Channel<T> GetOrCreate<T>() where T : struct, IEvent
        {
            var key = typeof(T);
            if (!_channels.TryGetValue(key, out var ch))
            {
                ch = new Channel<T>();
                _channels[key] = ch;
            }
            return (Channel<T>)ch;
        }

        private long NextId()
        {
            // 0 is reserved as the "None" sentinel for SubscriptionToken.
            _nextTokenId++;
            if (_nextTokenId == 0) _nextTokenId = 1;
            return _nextTokenId;
        }

        // -----------------------------------------------------------------
        // Internal channel machinery. Type-erased base + typed implementation.
        // -----------------------------------------------------------------

        private interface IChannel
        {
            bool Tombstone(long id);
        }

        private struct ActionEntry<T>  where T : struct, IEvent
        {
            public long       Id;
            public Action<T>  Action;
            public ActionEntry(long id, Action<T> action) { Id = id; Action = action; }
        }

        private struct HandlerEntry<T> where T : struct, IEvent
        {
            public long              Id;
            public IEventHandler<T>  Handler;
            public HandlerEntry(long id, IEventHandler<T> handler) { Id = id; Handler = handler; }
        }

        private sealed class Channel<T> : IChannel where T : struct, IEvent
        {
            public readonly List<ActionEntry<T>>  Actions  = new List<ActionEntry<T>>();
            public readonly List<HandlerEntry<T>> Handlers = new List<HandlerEntry<T>>();
            private bool _publishing;
            private bool _dirty;

            public int LiveCount
            {
                get
                {
                    int n = 0;
                    for (int i = 0; i < Actions.Count;  i++) if (Actions[i].Action   != null) n++;
                    for (int i = 0; i < Handlers.Count; i++) if (Handlers[i].Handler != null) n++;
                    return n;
                }
            }

            public void Publish(in T evt)
            {
                _publishing = true;
                try
                {
                    for (int i = 0; i < Actions.Count; i++)
                    {
                        var a = Actions[i].Action;
                        if (a != null) a(evt);
                    }
                    for (int i = 0; i < Handlers.Count; i++)
                    {
                        var h = Handlers[i].Handler;
                        if (h != null) h.Handle(in evt);
                    }
                }
                finally
                {
                    _publishing = false;
                    if (_dirty) Prune();
                }
            }

            public bool Tombstone(long id)
            {
                for (int i = 0; i < Actions.Count; i++)
                {
                    if (Actions[i].Id == id)
                    {
                        Actions[i] = new ActionEntry<T>(id, null);
                        if (_publishing) _dirty = true;
                        else             Actions.RemoveAt(i);
                        return true;
                    }
                }
                for (int i = 0; i < Handlers.Count; i++)
                {
                    if (Handlers[i].Id == id)
                    {
                        Handlers[i] = new HandlerEntry<T>(id, null);
                        if (_publishing) _dirty = true;
                        else             Handlers.RemoveAt(i);
                        return true;
                    }
                }
                return false;
            }

            private void Prune()
            {
                int write = 0;
                for (int read = 0; read < Actions.Count; read++)
                    if (Actions[read].Action != null) Actions[write++] = Actions[read];
                Actions.RemoveRange(write, Actions.Count - write);

                write = 0;
                for (int read = 0; read < Handlers.Count; read++)
                    if (Handlers[read].Handler != null) Handlers[write++] = Handlers[read];
                Handlers.RemoveRange(write, Handlers.Count - write);

                _dirty = false;
            }
        }
    }
}
