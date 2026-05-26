using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// An entity that combat can hit and drain health from.
    ///
    /// Combat reads <see cref="Position"/> and <see cref="Faction"/> to
    /// resolve hits, then mutates the implementer's state via
    /// <see cref="ReceiveDamage"/> / <see cref="GrantIframes"/>. The
    /// implementer owns the actual health and iframe storage; combat is
    /// stateless with respect to entity health.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>Stable identifier (matches what telemetry / events carry).</summary>
        string TargetId { get; }

        Position2D Position { get; }

        byte Faction { get; }

        int Health    { get; }
        int MaxHealth { get; }
        bool IsAlive  { get; }

        /// <summary>True while iframes are active (combat treats the target as untouchable).</summary>
        bool IsIframed { get; }

        /// <summary>World-clock tick at which iframes end. Implementer is responsible for the elapsed-time check.</summary>
        long IframeUntilTicks { get; }

        /// <summary>
        /// Reduce health by <paramref name="amount"/>, clamped to 0. Must
        /// not raise events — combat publishes events itself, so
        /// implementations stay UI/animation-free.
        /// </summary>
        void ReceiveDamage(int amount);

        /// <summary>Set <see cref="IframeUntilTicks"/> to <paramref name="untilTicks"/>.</summary>
        void GrantIframes(long untilTicks);
    }
}
