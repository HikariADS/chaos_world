using System;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// The runtime binding of a user to a weapon. One per equipped user;
    /// owned by <see cref="WeaponRuntime"/>. Carries the dynamic bits of
    /// state that don't belong on the immutable <see cref="WeaponDefinition"/>:
    ///   - <see cref="CurrentEvolutionProfile"/> (mutated by
    ///     <see cref="WeaponRuntime.EvaluateEvolution"/>);
    ///   - cooldown gate (<see cref="NextReadyTicks"/>,
    ///     <see cref="LastAttackTicks"/>), both written when an
    ///     <see cref="WeaponRuntime.Attack"/> resolves.
    ///
    /// All mutators are <c>internal</c> — only the Weapon module may
    /// change loadout state. External callers (tests, Bootstrap) read the
    /// public getters and treat the object as observation-only.
    /// </summary>
    public sealed class WeaponLoadout
    {
        public IWeaponUser User   { get; }
        public IWeapon     Weapon { get; }

        public WeaponEvolutionProfile CurrentEvolutionProfile { get; private set; }
        public long                   LastAttackTicks         { get; private set; }
        public long                   NextReadyTicks          { get; private set; }

        internal WeaponLoadout(
            IWeaponUser            user,
            IWeapon                weapon,
            WeaponEvolutionProfile initialProfile,
            long                   createdAtTicks)
        {
            User                    = user           ?? throw new ArgumentNullException(nameof(user));
            Weapon                  = weapon         ?? throw new ArgumentNullException(nameof(weapon));
            CurrentEvolutionProfile = initialProfile ?? throw new ArgumentNullException(nameof(initialProfile));
            LastAttackTicks         = createdAtTicks;
            NextReadyTicks          = createdAtTicks; // ready immediately on equip
        }

        /// <summary>True if <paramref name="timestampTicks"/> is at or past the cooldown gate.</summary>
        public bool IsReady(long timestampTicks) => timestampTicks >= NextReadyTicks;

        internal void SetEvolutionProfile(WeaponEvolutionProfile profile)
        {
            CurrentEvolutionProfile = profile ?? throw new ArgumentNullException(nameof(profile));
        }

        internal void RecordAttack(long performedAtTicks, long cooldownTicks)
        {
            if (cooldownTicks < 0L)
                throw new ArgumentOutOfRangeException(nameof(cooldownTicks), "must be non-negative");
            LastAttackTicks = performedAtTicks;
            NextReadyTicks  = performedAtTicks + cooldownTicks;
        }

        public override string ToString()
            => "Loadout(" + User.UserId + " ⇆ " + Weapon.Definition.Id +
               " " + CurrentEvolutionProfile.Id +
               " ready@" + NextReadyTicks + ")";
    }
}
