namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// An entity that can equip and wield weapons.
    ///
    /// The Weapon module deliberately keeps this surface minimal: only the
    /// stable <see cref="UserId"/> is required. Position, facing, faction,
    /// and similar combat-side concerns belong to <c>Gameplay.Combat.IAttacker</c>;
    /// Bootstrap is responsible for stitching the two interfaces onto the
    /// same concrete entity if it wants weapon-driven combat.
    /// </summary>
    public interface IWeaponUser
    {
        /// <summary>Stable identifier (matches what events / persistence-DTOs use).</summary>
        string UserId { get; }
    }
}
