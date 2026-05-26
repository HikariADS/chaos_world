namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Static rank assigned to a <see cref="WeaponDefinition"/>. Higher
    /// tiers translate to better stats (more damage, more range, shorter
    /// cooldowns) via <see cref="WeaponModifier.ForTier"/>.
    ///
    /// Tier itself is not earned through XP or crafting — it is a property
    /// of the weapon authored at design time. How weapons enter the
    /// player's hands is outside this module's concern.
    /// </summary>
    public enum WeaponTier : byte
    {
        Mundane       = 0,
        Refined       = 1,
        Mastercrafted = 2,
        Legendary     = 3,
        Mythic        = 4,
    }
}
