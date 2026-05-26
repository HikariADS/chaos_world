using System;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Behavioral flags an evolved weapon may grant. These describe what
    /// downstream systems (Combat, Presentation) should treat differently;
    /// the Weapon module does **not** implement the behaviors — it merely
    /// declares them and lets Bootstrap wire the consequences.
    /// </summary>
    [Flags]
    public enum WeaponMechanics : byte
    {
        None          = 0,

        /// <summary>Ignore armor-style damage reductions.</summary>
        PiercesArmor  = 1 << 0,

        /// <summary>Hits more than one target.</summary>
        AoE           = 1 << 1,

        /// <summary>The parry window is wider than the default when this weapon is held.</summary>
        ExtendsParry  = 1 << 2,

        /// <summary>Each attack also grants brief iframes to the wielder.</summary>
        GrantsIframes = 1 << 3,

        /// <summary>Dashes chain into attacks without paying full cooldown.</summary>
        DashChain     = 1 << 4,
    }
}
