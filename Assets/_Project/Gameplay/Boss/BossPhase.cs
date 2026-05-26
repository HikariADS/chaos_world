using System;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// One stage of an encounter. Phases are ordered inside
    /// <see cref="BossDefinition.Phases"/> from "opening phase" (index 0,
    /// triggers at full health) to "final phase" (last index, triggers at
    /// the lowest health bracket). <see cref="BossRuntime"/> advances
    /// through them in order; phases are not skipped or revisited.
    ///
    /// All fields are pure static authoring:
    ///   - <see cref="HealthThresholdPercent"/> is a *declarative*
    ///     trigger — Boss never reads or writes boss HP, but external
    ///     systems (typically Combat-via-Bootstrap) read this value to
    ///     decide when to call <see cref="BossRuntime.AdvancePhase"/>.
    ///   - <see cref="DamageMultiplierPercent"/> and
    ///     <see cref="CooldownMultiplierPercent"/> scale the linked
    ///     <see cref="BossBehavior"/>'s base stats deterministically
    ///     (integer math, divided by 100, truncating).
    ///   - <see cref="BehaviorId"/> links to a <see cref="BossBehavior"/>
    ///     in the same <see cref="BossDefinition"/>.
    /// </summary>
    public sealed class BossPhase : IEquatable<BossPhase>
    {
        public string Id                        { get; }
        public int    HealthThresholdPercent    { get; }
        public int    DamageMultiplierPercent   { get; }
        public int    CooldownMultiplierPercent { get; }
        public string BehaviorId                { get; }

        public BossPhase(
            string id,
            int    healthThresholdPercent,
            int    damageMultiplierPercent,
            int    cooldownMultiplierPercent,
            string behaviorId)
        {
            if (string.IsNullOrEmpty(id))         throw new ArgumentException("id required",         nameof(id));
            if (string.IsNullOrEmpty(behaviorId)) throw new ArgumentException("behaviorId required", nameof(behaviorId));
            if (healthThresholdPercent    < 0 || healthThresholdPercent    > 100)
                throw new ArgumentOutOfRangeException(nameof(healthThresholdPercent), "must be in [0,100]");
            if (damageMultiplierPercent   < 0)
                throw new ArgumentOutOfRangeException(nameof(damageMultiplierPercent),   "must be non-negative");
            if (cooldownMultiplierPercent < 0)
                throw new ArgumentOutOfRangeException(nameof(cooldownMultiplierPercent), "must be non-negative");

            Id                        = id;
            HealthThresholdPercent    = healthThresholdPercent;
            DamageMultiplierPercent   = damageMultiplierPercent;
            CooldownMultiplierPercent = cooldownMultiplierPercent;
            BehaviorId                = behaviorId;
        }

        public bool Equals(BossPhase other)
            => other != null && string.Equals(Id, other.Id, StringComparison.Ordinal);

        public override bool Equals(object obj) => Equals(obj as BossPhase);

        public override int GetHashCode()
            => Id != null ? StringComparer.Ordinal.GetHashCode(Id) : 0;

        public override string ToString()
            => "Phase(" + Id +
               " th="   + HealthThresholdPercent   + "%" +
               " dmg%=" + DamageMultiplierPercent +
               " cd%="  + CooldownMultiplierPercent +
               " →"     + BehaviorId + ")";
    }
}
