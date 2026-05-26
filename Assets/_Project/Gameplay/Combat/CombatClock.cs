using System;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Monotonic combat clock. Identical contract to
    /// <c>Gameplay.World.WorldClock</c> but owned by combat — siblings
    /// don't share state (asmdef sibling rule), and combat's tick rate
    /// may eventually differ from world's.
    ///
    /// Bootstrap is responsible for keeping the two clocks in sync if
    /// gameplay needs them to advance together (e.g. by feeding the same
    /// per-frame <c>long</c> delta to both).
    /// </summary>
    public sealed class CombatClock
    {
        public long TimeTicks { get; private set; }

        public TimeSpan Time => TimeSpan.FromTicks(TimeTicks);

        public CombatClock(long startTicks = 0L)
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

        public override string ToString() => "CombatClock(" + Time + ")";
    }
}
