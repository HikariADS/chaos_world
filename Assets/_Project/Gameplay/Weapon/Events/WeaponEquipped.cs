using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Weapon.Events
{
    /// <summary>
    /// Published when <see cref="WeaponRuntime.Equip"/> succeeds. If the
    /// user already had a weapon, a <see cref="WeaponUnequipped"/> for the
    /// old weapon is published *first*, then this event for the new one.
    /// </summary>
    [Serializable]
    public readonly struct WeaponEquipped : IEvent
    {
        public readonly string     UserId;
        public readonly string     WeaponId;
        public readonly WeaponTier Tier;
        public readonly long       TimestampTicks;

        public WeaponEquipped(string userId, string weaponId, WeaponTier tier, long timestampTicks)
        {
            UserId         = userId   ?? string.Empty;
            WeaponId       = weaponId ?? string.Empty;
            Tier           = tier;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "WeaponEquipped(" + UserId + " ⇆ " + WeaponId +
               " T" + (int)Tier + " @" + TimestampTicks + ")";
    }
}
