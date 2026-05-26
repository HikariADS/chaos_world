namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// A concrete weapon instance held by some user. Wraps a
    /// <see cref="WeaponDefinition"/> — everything dynamic about the weapon
    /// (current evolution, cooldown timer, telemetry-driven mechanics) lives
    /// on the user's <see cref="WeaponLoadout"/>, not on the weapon itself.
    ///
    /// Implementations live outside this module — e.g. a content-authored
    /// inventory item, or a test fixture. The Weapon module never
    /// constructs concrete weapons.
    /// </summary>
    public interface IWeapon
    {
        WeaponDefinition Definition { get; }
    }
}
