using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Weapon.Events
{
    /// <summary>
    /// Published when <see cref="WeaponRuntime.Unequip"/> succeeds, or when
    /// an <see cref="WeaponRuntime.Equip"/> replaces an existing weapon
    /// (in which case the *old* weapon's id is carried here).
    /// </summary>
    [Serializable]
    public readonly struct WeaponUnequipped : IEvent
    {
        public readonly string UserId;
        public readonly string WeaponId;
        public readonly long   TimestampTicks;

        public WeaponUnequipped(string userId, string weaponId, long timestampTicks)
        {
            UserId         = userId   ?? string.Empty;
            WeaponId       = weaponId ?? string.Empty;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "WeaponUnequipped(" + UserId + " ⇎ " + WeaponId +
               " @" + TimestampTicks + ")";
    }
}
