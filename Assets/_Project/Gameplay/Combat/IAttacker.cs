using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// An entity that can initiate attacks.
    ///
    /// Combat reads the attacker's <see cref="Position"/> and
    /// <see cref="FacingX"/>/<see cref="FacingY"/> to compute hitbox
    /// placement, and <see cref="Faction"/> to skip friendly fire.
    ///
    /// Implementations live outside this module (e.g. a future Player
    /// gameplay system, or an Enemy gameplay system). Combat itself never
    /// holds concrete attackers.
    /// </summary>
    public interface IAttacker
    {
        /// <summary>Stable identifier (matches what telemetry / events carry).</summary>
        string AttackerId { get; }

        Position2D Position { get; }

        /// <summary>Unit facing vector. Used as the forward direction for hitboxes.</summary>
        float FacingX { get; }

        /// <summary>Unit facing vector. Used as the forward direction for hitboxes.</summary>
        float FacingY { get; }

        byte Faction { get; }
    }
}
