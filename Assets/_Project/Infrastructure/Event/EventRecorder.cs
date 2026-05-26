using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Infrastructure.Event
{
    /// <summary>
    /// Records typed events into an in-memory history for debug + replay.
    ///
    /// Use <see cref="Watch{T}"/> to start recording a given event type. Call
    /// <see cref="Start"/> to begin capturing (no-op when stopped, so the
    /// hot publish path stays allocation-free). <see cref="History"/> is
    /// ordered by global capture ordinal.
    ///
    /// Recording inherently boxes events (heterogeneous type storage). This
    /// is intentional and confined to the debug path; it does not affect
    /// <see cref="EventBus.Publish{T}"/> when recording is off.
    /// </summary>
    public sealed class EventRecorder
    {
        private readonly IEventBus _bus;
        private readonly List<RecordedEvent> _history = new List<RecordedEvent>();
        private readonly List<ITypeRecord>   _records = new List<ITypeRecord>();
        private readonly Func<DateTime>      _utcNow;
        private long _nextOrdinal;

        public EventRecorder(IEventBus bus, Func<DateTime> utcNow = null)
        {
            _bus    = bus    ?? throw new ArgumentNullException(nameof(bus));
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public bool IsRecording { get; private set; }
        public int  Capacity    { get; set; } = 1024;

        public IReadOnlyList<RecordedEvent> History => _history;

        public void Start() => IsRecording = true;
        public void Stop()  => IsRecording = false;

        public void Clear()
        {
            _history.Clear();
            _nextOrdinal = 0;
        }

        public void StopAll()
        {
            for (int i = 0; i < _records.Count; i++) _records[i].Unsubscribe(_bus);
            _records.Clear();
        }

        /// <summary>
        /// Begin recording events of type <typeparamref name="T"/>. Safe to
        /// call multiple times — duplicate watches are coalesced.
        /// </summary>
        public void Watch<T>() where T : struct, IEvent
        {
            for (int i = 0; i < _records.Count; i++)
                if (_records[i].EventType == typeof(T)) return;

            var rec = new TypedRecord<T>(this);
            rec.Subscribe(_bus);
            _records.Add(rec);
        }

        /// <summary>Stop recording events of type <typeparamref name="T"/>.</summary>
        public bool Unwatch<T>() where T : struct, IEvent
        {
            for (int i = 0; i < _records.Count; i++)
            {
                if (_records[i].EventType == typeof(T))
                {
                    _records[i].Unsubscribe(_bus);
                    _records.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        internal void Capture(string typeName, object boxedPayload, ITypeRecord origin)
        {
            if (!IsRecording) return;
            if (Capacity > 0 && _history.Count >= Capacity)
                _history.RemoveAt(0);
            _history.Add(new RecordedEvent(
                ordinal:   _nextOrdinal++,
                timestamp: _utcNow(),
                typeName:  typeName,
                payload:   boxedPayload,
                origin:    origin));
        }

        // -----------------------------------------------------------------
        // Public record type.
        // -----------------------------------------------------------------

        public readonly struct RecordedEvent
        {
            public readonly long     Ordinal;
            public readonly DateTime Timestamp;
            public readonly string   TypeName;
            public readonly object   Payload;
            internal readonly ITypeRecord Origin;

            internal RecordedEvent(long ordinal, DateTime timestamp, string typeName,
                                   object payload, ITypeRecord origin)
            {
                Ordinal   = ordinal;
                Timestamp = timestamp;
                TypeName  = typeName;
                Payload   = payload;
                Origin    = origin;
            }

            public override string ToString()
                => "[" + Ordinal + "] " + Timestamp.ToString("HH:mm:ss.fff") +
                   " " + TypeName + " " + (Payload != null ? Payload.ToString() : "(null)");
        }

        // -----------------------------------------------------------------
        // Internal per-type recorder (interface keeps the dispatch typed).
        // -----------------------------------------------------------------

        internal interface ITypeRecord
        {
            Type EventType { get; }
            void Subscribe(IEventBus bus);
            void Unsubscribe(IEventBus bus);
            void Replay(IEventBus bus, object payload);
        }

        private sealed class TypedRecord<T> : ITypeRecord where T : struct, IEvent
        {
            private readonly EventRecorder _owner;
            private SubscriptionToken     _token;

            public TypedRecord(EventRecorder owner) { _owner = owner; }

            public Type EventType => typeof(T);

            public void Subscribe(IEventBus bus)
            {
                _token = bus.Subscribe<T>(OnPublished);
            }

            public void Unsubscribe(IEventBus bus)
            {
                bus.Unsubscribe(_token);
                _token = SubscriptionToken.None;
            }

            public void Replay(IEventBus bus, object payload)
            {
                if (payload is T typed) bus.Publish(in typed);
            }

            private void OnPublished(T evt)
            {
                if (!_owner.IsRecording) return;
                _owner.Capture(typeof(T).Name, evt, this);
            }
        }
    }
}
