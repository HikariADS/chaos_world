using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Infrastructure.Event
{
    /// <summary>
    /// Replays a captured history (produced by <see cref="EventRecorder"/>)
    /// onto a target <see cref="IEventBus"/>.
    ///
    /// The replay preserves the original ordinal order. The dispatch is
    /// typed because each captured event keeps a reference to the typed
    /// record that produced it (no reflection).
    /// </summary>
    public sealed class EventReplay
    {
        private readonly IEventBus _target;

        public EventReplay(IEventBus target)
        {
            _target = target ?? throw new ArgumentNullException(nameof(target));
        }

        /// <summary>Replay every entry in <paramref name="history"/>.</summary>
        public int ReplayAll(EventRecorder history)
        {
            if (history == null) throw new ArgumentNullException(nameof(history));
            int dispatched = 0;
            var entries = history.History;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.Origin == null) continue;
                entry.Origin.Replay(_target, entry.Payload);
                dispatched++;
            }
            return dispatched;
        }

        /// <summary>
        /// Replay only entries matching <paramref name="filter"/> (called once
        /// per recorded event, takes the typeName and ordinal).
        /// </summary>
        public int ReplayWhere(EventRecorder history, Func<EventRecorder.RecordedEvent, bool> filter)
        {
            if (history == null) throw new ArgumentNullException(nameof(history));
            if (filter  == null) throw new ArgumentNullException(nameof(filter));
            int dispatched = 0;
            var entries = history.History;
            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.Origin == null) continue;
                if (!filter(entry))       continue;
                entry.Origin.Replay(_target, entry.Payload);
                dispatched++;
            }
            return dispatched;
        }
    }
}
