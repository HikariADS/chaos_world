using System;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Pure-value cooldown timer. Stores the world-tick at which the
    /// timer expires; <see cref="Ready"/> is "any tick ≥ this value".
    ///
    /// Tick-based (no <c>float</c>, no <c>DateTime</c>) so it stays
    /// deterministic and replay-friendly.
    /// </summary>
    [Serializable]
    public readonly struct Cooldown : IEquatable<Cooldown>
    {
        public readonly long ExpiresAtTicks;

        public Cooldown(long expiresAtTicks)
        {
            ExpiresAtTicks = expiresAtTicks;
        }

        public bool IsReady(long now) => now >= ExpiresAtTicks;

        public long Remaining(long now)
            => ExpiresAtTicks > now ? ExpiresAtTicks - now : 0L;

        /// <summary>Returns a new cooldown that expires at <c>now + durationTicks</c>.</summary>
        public static Cooldown TriggerAt(long now, long durationTicks)
        {
            if (durationTicks < 0L)
                throw new ArgumentOutOfRangeException(nameof(durationTicks), "must be non-negative");
            return new Cooldown(now + durationTicks);
        }

        /// <summary>A cooldown that is already expired (ready at tick 0+).</summary>
        public static readonly Cooldown Ready = default;

        public bool Equals(Cooldown other)       => ExpiresAtTicks == other.ExpiresAtTicks;
        public override bool Equals(object obj)  => obj is Cooldown c && Equals(c);
        public override int GetHashCode()        => ExpiresAtTicks.GetHashCode();
        public static bool operator ==(Cooldown a, Cooldown b) => a.Equals(b);
        public static bool operator !=(Cooldown a, Cooldown b) => !a.Equals(b);

        public override string ToString() => "Cooldown(expires=" + ExpiresAtTicks + ")";
    }
}
