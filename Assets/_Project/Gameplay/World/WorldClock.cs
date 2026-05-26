using System;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// Monotonic in-game clock for the runtime world. Pure C#, no
    /// <c>UnityEngine.Time</c>, no floating-point.
    ///
    /// The gameplay loop (eventually wired by Bootstrap) calls
    /// <see cref="AdvanceTicks"/> with the per-frame duration in
    /// <see cref="TimeSpan"/> ticks. Using <c>long</c> ticks keeps the clock
    /// deterministic and replay-friendly — no rounding errors from
    /// accumulating <c>float</c> deltas.
    /// </summary>
    public sealed class WorldClock
    {
        public long TimeTicks { get; private set; }

        public TimeSpan Time => TimeSpan.FromTicks(TimeTicks);

        public WorldClock(long startTicks = 0L)
        {
            if (startTicks < 0L) throw new ArgumentOutOfRangeException(nameof(startTicks));
            TimeTicks = startTicks;
        }

        /// <summary>Advance the clock by <paramref name="ticks"/>. Must be non-negative.</summary>
        public void AdvanceTicks(long ticks)
        {
            if (ticks < 0L) throw new ArgumentOutOfRangeException(nameof(ticks), "must be non-negative");
            TimeTicks += ticks;
        }

        public void Reset(long ticks = 0L)
        {
            if (ticks < 0L) throw new ArgumentOutOfRangeException(nameof(ticks));
            TimeTicks = ticks;
        }

        public override string ToString() => "Clock(" + Time + ")";
    }
}
