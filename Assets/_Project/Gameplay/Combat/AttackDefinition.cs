using System;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Immutable description of an attack: timings, hitbox, base damage,
    /// cooldown. Pure data — no behaviour, no Unity refs, no save coupling.
    /// Authored content (ScriptableObjects, JSON, etc.) eventually projects
    /// into instances of this struct at runtime.
    /// </summary>
    [Serializable]
    public readonly struct AttackDefinition : IEquatable<AttackDefinition>
    {
        public readonly string      Id;
        public readonly int         BaseDamage;
        public readonly long        WindupTicks;
        public readonly long        ActiveTicks;
        public readonly long        RecoveryTicks;
        public readonly long        CooldownTicks;
        public readonly HitboxShape Hitbox;

        /// <summary>
        /// Reach of the hitbox. Interpretation depends on
        /// <see cref="Hitbox"/>: forward-line length, radius, or
        /// box half-width.
        /// </summary>
        public readonly float Range;

        public readonly bool         IsCritical;
        public readonly DamageSource Source;

        public AttackDefinition(
            string       id,
            int          baseDamage,
            long         windupTicks,
            long         activeTicks,
            long         recoveryTicks,
            long         cooldownTicks,
            HitboxShape  hitbox,
            float        range,
            bool         isCritical = false,
            DamageSource source     = DamageSource.Melee)
        {
            if (baseDamage    < 0)   throw new ArgumentOutOfRangeException(nameof(baseDamage),    "must be ≥ 0");
            if (windupTicks   < 0L)  throw new ArgumentOutOfRangeException(nameof(windupTicks),   "must be ≥ 0");
            if (activeTicks   <= 0L) throw new ArgumentOutOfRangeException(nameof(activeTicks),   "must be > 0 (a hitbox must exist at least 1 tick)");
            if (recoveryTicks < 0L)  throw new ArgumentOutOfRangeException(nameof(recoveryTicks), "must be ≥ 0");
            if (cooldownTicks < 0L)  throw new ArgumentOutOfRangeException(nameof(cooldownTicks), "must be ≥ 0");
            if (range         < 0f)  throw new ArgumentOutOfRangeException(nameof(range),         "must be ≥ 0");

            Id            = id ?? string.Empty;
            BaseDamage    = baseDamage;
            WindupTicks   = windupTicks;
            ActiveTicks   = activeTicks;
            RecoveryTicks = recoveryTicks;
            CooldownTicks = cooldownTicks;
            Hitbox        = hitbox;
            Range         = range;
            IsCritical    = isCritical;
            Source        = source;
        }

        /// <summary>Total duration of the attack from start to end (Done).</summary>
        public long TotalTicks => WindupTicks + ActiveTicks + RecoveryTicks;

        public bool Equals(AttackDefinition other)
            => string.Equals(Id, other.Id, StringComparison.Ordinal)
               && BaseDamage    == other.BaseDamage
               && WindupTicks   == other.WindupTicks
               && ActiveTicks   == other.ActiveTicks
               && RecoveryTicks == other.RecoveryTicks
               && CooldownTicks == other.CooldownTicks
               && Hitbox        == other.Hitbox
               && Range.Equals(other.Range)
               && IsCritical    == other.IsCritical
               && Source        == other.Source;

        public override bool Equals(object obj) => obj is AttackDefinition d && Equals(d);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = Id?.GetHashCode() ?? 0;
                h = (h * 397) ^ BaseDamage;
                h = (h * 397) ^ WindupTicks  .GetHashCode();
                h = (h * 397) ^ ActiveTicks  .GetHashCode();
                h = (h * 397) ^ RecoveryTicks.GetHashCode();
                h = (h * 397) ^ CooldownTicks.GetHashCode();
                h = (h * 397) ^ (int)Hitbox;
                h = (h * 397) ^ Range.GetHashCode();
                h = (h * 397) ^ (IsCritical ? 1 : 0);
                h = (h * 397) ^ (int)Source;
                return h;
            }
        }

        public override string ToString()
            => "Attack(" + Id + ", dmg=" + BaseDamage +
               ", w=" + WindupTicks + "/a=" + ActiveTicks + "/r=" + RecoveryTicks +
               ", cd=" + CooldownTicks + ", " + Hitbox + " r=" + Range + ")";
    }
}
