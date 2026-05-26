using System;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Immutable static descriptor of a weapon. Authored data — there is no
    /// runtime mutation, no leveling, no enchantment. Carries:
    ///   - a stable id (matches what events / persistence-DTOs use);
    ///   - a <see cref="WeaponTier"/> (stat band);
    ///   - base damage, range, and cooldown (in ticks), interpreted by the
    ///     downstream attack system.
    ///
    /// Range is an opaque integer unit; this module never converts it to a
    /// world distance. Bootstrap (or any consumer) is free to multiply by a
    /// scene-specific scale when building a <c>Combat.AttackDefinition</c>.
    /// </summary>
    [Serializable]
    public readonly struct WeaponDefinition : IEquatable<WeaponDefinition>
    {
        public readonly string     Id;
        public readonly WeaponTier Tier;
        public readonly int        BaseDamage;
        public readonly int        BaseRange;
        public readonly long       BaseCooldownTicks;

        public WeaponDefinition(
            string     id,
            WeaponTier tier,
            int        baseDamage,
            int        baseRange,
            long       baseCooldownTicks)
        {
            if (string.IsNullOrEmpty(id))         throw new ArgumentException("id must be non-empty", nameof(id));
            if (baseDamage        < 0)            throw new ArgumentOutOfRangeException(nameof(baseDamage),        "must be non-negative");
            if (baseRange         < 0)            throw new ArgumentOutOfRangeException(nameof(baseRange),         "must be non-negative");
            if (baseCooldownTicks < 0L)           throw new ArgumentOutOfRangeException(nameof(baseCooldownTicks), "must be non-negative");

            Id                = id;
            Tier              = tier;
            BaseDamage        = baseDamage;
            BaseRange         = baseRange;
            BaseCooldownTicks = baseCooldownTicks;
        }

        public bool Equals(WeaponDefinition other)
            => string.Equals(Id, other.Id, StringComparison.Ordinal) &&
               Tier              == other.Tier &&
               BaseDamage        == other.BaseDamage &&
               BaseRange         == other.BaseRange &&
               BaseCooldownTicks == other.BaseCooldownTicks;

        public override bool Equals(object obj) => obj is WeaponDefinition o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Id != null ? StringComparer.Ordinal.GetHashCode(Id) : 0;
                h = (h * 397) ^ (int)Tier;
                h = (h * 397) ^ BaseDamage;
                h = (h * 397) ^ BaseRange;
                h = (h * 397) ^ BaseCooldownTicks.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "Weapon(" + Id + " T" + ((int)Tier) +
               " dmg=" + BaseDamage +
               " rng=" + BaseRange +
               " cd="  + BaseCooldownTicks + "t)";
    }
}
