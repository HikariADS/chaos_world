using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Given an attack and a candidate pool, returns the deterministic,
    /// ordered list of <see cref="DamageContext"/>s that should be applied.
    /// Stateless and pure.
    /// </summary>
    public sealed class HitResolver
    {
        /// <summary>
        /// Filter <paramref name="candidates"/> against the attacker's
        /// hitbox and faction rules. The output preserves the order of the
        /// candidate enumeration — important for replayability.
        /// </summary>
        public IEnumerable<DamageContext> Resolve(
            AttackRuntime               attack,
            IEnumerable<IDamageable>    candidates,
            long                        nowTicks)
        {
            if (attack     == null) throw new ArgumentNullException(nameof(attack));
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));

            var def      = attack.Definition;
            var attacker = attack.Attacker;

            foreach (var candidate in candidates)
            {
                if (candidate == null)                                  continue;
                if (!Targeting.IsValidTarget(attacker, candidate))      continue;
                if (!Targeting.IsInHitbox(attacker, candidate, in def)) continue;

                yield return new DamageContext(
                    attacker:       attacker,
                    target:         candidate,
                    attackId:       def.Id,
                    baseDamage:     def.BaseDamage,
                    isCritical:     def.IsCritical,
                    source:         def.Source,
                    timestampTicks: nowTicks);
            }
        }
    }
}
