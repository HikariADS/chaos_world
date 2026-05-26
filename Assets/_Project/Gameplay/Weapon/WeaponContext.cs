using System;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Resolved attack snapshot produced by <see cref="WeaponRuntime.Attack"/>.
    /// Self-contained: a downstream system (Bootstrap, then Combat) can
    /// translate it into a concrete attack request without re-reading the
    /// weapon's definition or loadout.
    ///
    /// All numeric fields are post-modifier — the effective damage / range
    /// / cooldown after tier and the current
    /// <see cref="WeaponEvolutionProfile.Modifier"/> have been combined
    /// and applied to the definition's base values.
    /// <see cref="ProfileId"/> identifies which evolution form produced
    /// the snapshot; <see cref="Mechanics"/> mirrors the profile's mechanic
    /// flags so callers don't need to look the profile up again.
    /// </summary>
    [Serializable]
    public readonly struct WeaponContext : IEquatable<WeaponContext>
    {
        public readonly string          UserId;
        public readonly string          WeaponId;
        public readonly WeaponTier      Tier;
        public readonly string          ProfileId;
        public readonly WeaponModifier  Modifier;
        public readonly WeaponMechanics Mechanics;

        public readonly int  EffectiveDamage;
        public readonly int  EffectiveRange;
        public readonly long EffectiveCooldownTicks;

        public readonly long TimestampTicks;

        public WeaponContext(
            string          userId,
            string          weaponId,
            WeaponTier      tier,
            string          profileId,
            WeaponModifier  modifier,
            WeaponMechanics mechanics,
            int             effectiveDamage,
            int             effectiveRange,
            long            effectiveCooldownTicks,
            long            timestampTicks)
        {
            UserId                  = userId    ?? string.Empty;
            WeaponId                = weaponId  ?? string.Empty;
            Tier                    = tier;
            ProfileId               = profileId ?? string.Empty;
            Modifier                = modifier;
            Mechanics               = mechanics;
            EffectiveDamage         = effectiveDamage;
            EffectiveRange          = effectiveRange;
            EffectiveCooldownTicks  = effectiveCooldownTicks;
            TimestampTicks          = timestampTicks;
        }

        public bool Equals(WeaponContext other)
            => string.Equals(UserId,    other.UserId,    StringComparison.Ordinal) &&
               string.Equals(WeaponId,  other.WeaponId,  StringComparison.Ordinal) &&
               string.Equals(ProfileId, other.ProfileId, StringComparison.Ordinal) &&
               Tier                   == other.Tier &&
               Modifier               .Equals(other.Modifier) &&
               Mechanics              == other.Mechanics &&
               EffectiveDamage        == other.EffectiveDamage &&
               EffectiveRange         == other.EffectiveRange &&
               EffectiveCooldownTicks == other.EffectiveCooldownTicks &&
               TimestampTicks         == other.TimestampTicks;

        public override bool Equals(object obj) => obj is WeaponContext o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = UserId    != null ? StringComparer.Ordinal.GetHashCode(UserId)    : 0;
                h = (h * 397) ^ (WeaponId  != null ? StringComparer.Ordinal.GetHashCode(WeaponId)  : 0);
                h = (h * 397) ^ (ProfileId != null ? StringComparer.Ordinal.GetHashCode(ProfileId) : 0);
                h = (h * 397) ^ (int)Tier;
                h = (h * 397) ^ Modifier.GetHashCode();
                h = (h * 397) ^ (int)Mechanics;
                h = (h * 397) ^ EffectiveDamage;
                h = (h * 397) ^ EffectiveRange;
                h = (h * 397) ^ EffectiveCooldownTicks.GetHashCode();
                h = (h * 397) ^ TimestampTicks       .GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "WCtx(" + UserId + "/" + WeaponId +
               " T"  + (int)Tier +
               " "   + ProfileId +
               " dmg=" + EffectiveDamage +
               " rng=" + EffectiveRange +
               " cd="  + EffectiveCooldownTicks +
               " mx="  + Mechanics +
               " @"    + TimestampTicks + ")";
    }
}
