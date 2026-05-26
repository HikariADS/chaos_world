using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Gameplay.Weapon.Events;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Facade for the Weapon module. Owns the per-user
    /// <see cref="WeaponLoadout"/> registry, drives cooldowns, applies the
    /// (tier modifier) + (current profile modifier) stack at attack time,
    /// and publishes equip / unequip / evolve / attack events.
    ///
    /// What it does **not** do:
    ///   - It does not touch <c>Combat</c> — <see cref="Attack"/> only
    ///     returns a resolved <see cref="WeaponContext"/>. Bootstrap is
    ///     responsible for translating that into a combat attack request.
    ///   - It does not persist anything. The current
    ///     <see cref="WeaponEvolutionProfile"/> lives in
    ///     <see cref="WeaponLoadout"/> only.
    ///   - It does not auto-evaluate evolution. The owner decides when to
    ///     call <see cref="EvaluateEvolution"/> (e.g. on tick, on
    ///     encounter end).
    /// </summary>
    public sealed class WeaponRuntime
    {
        private readonly IEventBus      _bus;
        private readonly WeaponResolver _resolver;

        private readonly Dictionary<string, WeaponLoadout> _loadouts =
            new Dictionary<string, WeaponLoadout>(StringComparer.Ordinal);

        public WeaponRuntime(IEventBus bus, WeaponResolver resolver = null)
        {
            _bus      = bus      ?? throw new ArgumentNullException(nameof(bus));
            _resolver = resolver ?? new WeaponResolver();
        }

        /// <summary>Read-only view over all equipped loadouts.</summary>
        public IReadOnlyDictionary<string, WeaponLoadout> Loadouts => _loadouts;

        /// <summary>Resolver instance used by <see cref="EvaluateEvolution"/>.</summary>
        public WeaponResolver Resolver => _resolver;

        // ---------------------------------------------------------------
        // Equip / Unequip
        // ---------------------------------------------------------------

        /// <summary>
        /// Bind <paramref name="weapon"/> to <paramref name="user"/>. If the
        /// user already holds a weapon, that one is unequipped first (with
        /// a <see cref="WeaponUnequipped"/> event) before the new loadout
        /// is created and <see cref="WeaponEquipped"/> is published. The
        /// new loadout starts on the resolver's
        /// <see cref="WeaponResolver.DefaultProfile"/>.
        /// </summary>
        public WeaponLoadout Equip(IWeaponUser user, IWeapon weapon, long timestampTicks)
        {
            if (user   == null) throw new ArgumentNullException(nameof(user));
            if (weapon == null) throw new ArgumentNullException(nameof(weapon));
            if (string.IsNullOrEmpty(user.UserId))
                throw new ArgumentException("user.UserId must be non-empty", nameof(user));

            if (_loadouts.TryGetValue(user.UserId, out var existing))
            {
                _bus.Publish(new WeaponUnequipped(
                    userId:         user.UserId,
                    weaponId:       existing.Weapon.Definition.Id,
                    timestampTicks: timestampTicks));
            }

            var loadout = new WeaponLoadout(user, weapon, _resolver.DefaultProfile, timestampTicks);
            _loadouts[user.UserId] = loadout;

            _bus.Publish(new WeaponEquipped(
                userId:         user.UserId,
                weaponId:       weapon.Definition.Id,
                tier:           weapon.Definition.Tier,
                timestampTicks: timestampTicks));

            return loadout;
        }

        /// <summary>
        /// Remove the user's loadout. Returns <c>true</c> if there was one
        /// to remove (and a <see cref="WeaponUnequipped"/> was published),
        /// <c>false</c> if the user wasn't equipped.
        /// </summary>
        public bool Unequip(IWeaponUser user, long timestampTicks)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (!_loadouts.TryGetValue(user.UserId, out var loadout)) return false;

            _loadouts.Remove(user.UserId);
            _bus.Publish(new WeaponUnequipped(
                userId:         user.UserId,
                weaponId:       loadout.Weapon.Definition.Id,
                timestampTicks: timestampTicks));
            return true;
        }

        /// <summary>Lookup the loadout for <paramref name="user"/>, or <c>null</c> if not equipped.</summary>
        public WeaponLoadout GetLoadout(IWeaponUser user)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            return _loadouts.TryGetValue(user.UserId, out var l) ? l : null;
        }

        // ---------------------------------------------------------------
        // Attack
        // ---------------------------------------------------------------

        /// <summary>
        /// Resolve a swing for <paramref name="user"/> at <paramref name="timestampTicks"/>.
        /// Returns the produced <see cref="WeaponContext"/>, or <c>null</c>
        /// if the user is not equipped or is still on cooldown.
        ///
        /// On success the loadout's cooldown is advanced and
        /// <see cref="WeaponAttackPerformed"/> is published. The mechanic
        /// flags carried by the snapshot come entirely from the loadout's
        /// current <see cref="WeaponEvolutionProfile.Mechanics"/> — tier
        /// contributes only stats.
        /// </summary>
        public WeaponContext? Attack(IWeaponUser user, long timestampTicks)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (!_loadouts.TryGetValue(user.UserId, out var loadout))   return null;
            if (!loadout.IsReady(timestampTicks))                       return null;

            var def     = loadout.Weapon.Definition;
            var profile = loadout.CurrentEvolutionProfile;

            var tierMod = WeaponModifier.ForTier(def.Tier);
            var statMod = WeaponModifier.Combine(in tierMod, in profile.Modifier);

            int  effectiveDamage   = ((def.BaseDamage + statMod.DamageFlat) * statMod.DamagePercent) / 100;
            if (effectiveDamage < 0) effectiveDamage = 0;

            int  effectiveRange    = (def.BaseRange * statMod.RangePercent) / 100;
            if (effectiveRange < 0) effectiveRange = 0;

            long effectiveCooldown = (def.BaseCooldownTicks * statMod.CooldownPercent) / 100;
            if (effectiveCooldown < 0L) effectiveCooldown = 0L;

            loadout.RecordAttack(timestampTicks, effectiveCooldown);

            var ctx = new WeaponContext(
                userId:                 user.UserId,
                weaponId:               def.Id,
                tier:                   def.Tier,
                profileId:              profile.Id,
                modifier:               statMod,
                mechanics:              profile.Mechanics,
                effectiveDamage:        effectiveDamage,
                effectiveRange:         effectiveRange,
                effectiveCooldownTicks: effectiveCooldown,
                timestampTicks:         timestampTicks);

            _bus.Publish(new WeaponAttackPerformed(
                userId:         user.UserId,
                weaponId:       def.Id,
                profileId:      profile.Id,
                damage:         effectiveDamage,
                range:          effectiveRange,
                cooldownTicks:  effectiveCooldown,
                mechanics:      profile.Mechanics,
                timestampTicks: timestampTicks));

            return ctx;
        }

        // ---------------------------------------------------------------
        // Evolution
        // ---------------------------------------------------------------

        /// <summary>
        /// Re-evaluate the user's evolution profile from
        /// <paramref name="telemetry"/>. If the resolver returns a
        /// different profile than the current one (compared by
        /// <see cref="WeaponEvolutionProfile.Id"/>), the loadout is
        /// updated and <see cref="WeaponEvolved"/> is published.
        /// Otherwise this is a silent no-op.
        ///
        /// Returns the resolved profile (whether or not it changed). If
        /// the user is not equipped, returns the resolver's default
        /// profile without side effects.
        /// </summary>
        public WeaponEvolutionProfile EvaluateEvolution(
            IWeaponUser         user,
            in WeaponTelemetry  telemetry,
            long                timestampTicks)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (!_loadouts.TryGetValue(user.UserId, out var loadout))
                return _resolver.DefaultProfile;

            var newProfile = _resolver.Resolve(in telemetry);
            if (newProfile.Equals(loadout.CurrentEvolutionProfile))
                return loadout.CurrentEvolutionProfile;

            var oldProfile = loadout.CurrentEvolutionProfile;
            loadout.SetEvolutionProfile(newProfile);

            _bus.Publish(new WeaponEvolved(
                userId:            user.UserId,
                weaponId:          loadout.Weapon.Definition.Id,
                previousProfileId: oldProfile.Id,
                currentProfileId:  newProfile.Id,
                timestampTicks:    timestampTicks));

            return newProfile;
        }
    }
}
