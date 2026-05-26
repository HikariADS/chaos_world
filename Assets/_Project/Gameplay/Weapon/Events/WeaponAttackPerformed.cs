using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Weapon.Events
{
    /// <summary>
    /// Published when <see cref="WeaponRuntime.Attack"/> resolves an
    /// attack (i.e. the loadout is ready and a <see cref="WeaponContext"/>
    /// is produced). Mirrors the effective stats from the context so
    /// subscribers don't need to recompute them.
    ///
    /// This event is the Weapon module's "handoff" signal. Bootstrap
    /// listens to it (or to the returned <see cref="WeaponContext"/>) to
    /// invoke <c>Combat.CombatRuntime.BeginAttack</c> with an
    /// <c>AttackDefinition</c> built from the effective stats.
    /// </summary>
    [Serializable]
    public readonly struct WeaponAttackPerformed : IEvent
    {
        public readonly string          UserId;
        public readonly string          WeaponId;
        public readonly string          ProfileId;
        public readonly int             Damage;
        public readonly int             Range;
        public readonly long            CooldownTicks;
        public readonly WeaponMechanics Mechanics;
        public readonly long            TimestampTicks;

        public WeaponAttackPerformed(
            string          userId,
            string          weaponId,
            string          profileId,
            int             damage,
            int             range,
            long            cooldownTicks,
            WeaponMechanics mechanics,
            long            timestampTicks)
        {
            UserId         = userId    ?? string.Empty;
            WeaponId       = weaponId  ?? string.Empty;
            ProfileId      = profileId ?? string.Empty;
            Damage         = damage;
            Range          = range;
            CooldownTicks  = cooldownTicks;
            Mechanics      = mechanics;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "WeaponAttackPerformed(" + UserId + "/" + WeaponId +
               " " + ProfileId +
               " dmg=" + Damage +
               " rng=" + Range +
               " cd="  + CooldownTicks +
               " mx="  + Mechanics +
               " @"    + TimestampTicks + ")";
    }
}
