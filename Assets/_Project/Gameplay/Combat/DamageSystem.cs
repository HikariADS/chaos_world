using System;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Applies a <see cref="DamageContext"/> to its target. Single
    /// responsibility: mutate the target's health and iframe state,
    /// return a <see cref="DamageResult"/> describing what happened.
    ///
    /// The system has no event-publishing responsibility — that belongs to
    /// <see cref="CombatRuntime"/>, which owns the bus. This keeps damage
    /// math testable in isolation.
    ///
    /// Iframes are checked here. Parries are **not** — they are inspected
    /// upstream (via <see cref="IHitReceiver.TryParry"/>) and never reach
    /// this system on success.
    /// </summary>
    public sealed class DamageSystem
    {
        /// <summary>
        /// Apply <paramref name="ctx"/> to <c>ctx.Target</c>. Idempotent on
        /// dead targets (returns a zero-damage result without touching state).
        /// </summary>
        public DamageResult Apply(in DamageContext ctx)
        {
            var target = ctx.Target ?? throw new ArgumentNullException(nameof(ctx) + ".Target");

            // Already dead → no-op.
            if (!target.IsAlive)
            {
                return new DamageResult(
                    attackerId:      ctx.Attacker?.AttackerId,
                    targetId:        target.TargetId,
                    attackId:        ctx.AttackId,
                    rawDamage:       ctx.BaseDamage,
                    finalDamage:     0,
                    isCritical:      ctx.IsCritical,
                    wasIframed:      false,
                    wasParried:      false,
                    targetDowned:    false,
                    timestampTicks:  ctx.TimestampTicks);
            }

            // Iframes absorb the hit entirely.
            if (target.IsIframed)
            {
                return new DamageResult(
                    attackerId:      ctx.Attacker?.AttackerId,
                    targetId:        target.TargetId,
                    attackId:        ctx.AttackId,
                    rawDamage:       ctx.BaseDamage,
                    finalDamage:     0,
                    isCritical:      ctx.IsCritical,
                    wasIframed:      true,
                    wasParried:      false,
                    targetDowned:    false,
                    timestampTicks:  ctx.TimestampTicks);
            }

            int raw   = ctx.BaseDamage;
            int final = ctx.IsCritical ? raw * 2 : raw;
            if (final < 0) final = 0;

            int before = target.Health;
            target.ReceiveDamage(final);
            int after  = target.Health;

            bool downed = before > 0 && after == 0;

            return new DamageResult(
                attackerId:      ctx.Attacker?.AttackerId,
                targetId:        target.TargetId,
                attackId:        ctx.AttackId,
                rawDamage:       raw,
                finalDamage:     final,
                isCritical:      ctx.IsCritical,
                wasIframed:      false,
                wasParried:      false,
                targetDowned:    downed,
                timestampTicks:  ctx.TimestampTicks);
        }

        /// <summary>
        /// Build the parry-equivalent of <see cref="Apply"/>: zero damage,
        /// <c>WasParried = true</c>. No state mutation.
        /// </summary>
        public DamageResult Parried(in DamageContext ctx)
        {
            return new DamageResult(
                attackerId:      ctx.Attacker?.AttackerId,
                targetId:        ctx.Target?.TargetId,
                attackId:        ctx.AttackId,
                rawDamage:       ctx.BaseDamage,
                finalDamage:     0,
                isCritical:      ctx.IsCritical,
                wasIframed:      false,
                wasParried:      true,
                targetDowned:    false,
                timestampTicks:  ctx.TimestampTicks);
        }
    }
}
