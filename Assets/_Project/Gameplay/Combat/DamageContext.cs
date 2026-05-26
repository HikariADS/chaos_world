using System;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Input to <see cref="DamageSystem.Apply"/>: who is hitting what, with
    /// what attack, at what time. Pure data — produced by
    /// <see cref="HitResolver"/>, consumed by <see cref="DamageSystem"/>.
    /// </summary>
    public readonly struct DamageContext
    {
        public readonly IAttacker    Attacker;
        public readonly IDamageable  Target;
        public readonly string       AttackId;
        public readonly int          BaseDamage;
        public readonly bool         IsCritical;
        public readonly DamageSource Source;
        public readonly long         TimestampTicks;

        public DamageContext(
            IAttacker    attacker,
            IDamageable  target,
            string       attackId,
            int          baseDamage,
            bool         isCritical,
            DamageSource source,
            long         timestampTicks)
        {
            Attacker       = attacker ?? throw new ArgumentNullException(nameof(attacker));
            Target         = target   ?? throw new ArgumentNullException(nameof(target));
            AttackId       = attackId ?? string.Empty;
            BaseDamage     = baseDamage;
            IsCritical     = isCritical;
            Source         = source;
            TimestampTicks = timestampTicks;
        }

        public override string ToString()
            => "DmgCtx(" + Attacker.AttackerId + "→" + Target.TargetId +
               " " + AttackId + " dmg=" + BaseDamage +
               (IsCritical ? "!" : "") + " " + Source + " @" + TimestampTicks + ")";
    }
}
