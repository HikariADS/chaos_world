using System;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Read-only view of a <see cref="BossEncounter"/> at one tick. Useful
    /// for telemetry / UI bridges that want to read encounter state
    /// without holding a mutable reference. Pure data — no methods on the
    /// encounter or definition are exposed through this struct.
    /// </summary>
    [Serializable]
    public readonly struct BossSnapshot : IEquatable<BossSnapshot>
    {
        public readonly string BossId;
        public readonly string TargetId;
        public readonly int    CurrentPhaseIndex;
        public readonly int    TotalPhases;
        public readonly string CurrentPhaseId;
        public readonly string CurrentBehaviorId;
        public readonly int    EffectiveDamage;
        public readonly long   EffectiveCooldownTicks;
        public readonly long   StartedAtTicks;
        public readonly long   TimestampTicks;
        public readonly bool   IsCompleted;

        public BossSnapshot(
            string bossId,
            string targetId,
            int    currentPhaseIndex,
            int    totalPhases,
            string currentPhaseId,
            string currentBehaviorId,
            int    effectiveDamage,
            long   effectiveCooldownTicks,
            long   startedAtTicks,
            long   timestampTicks,
            bool   isCompleted)
        {
            BossId                 = bossId             ?? string.Empty;
            TargetId               = targetId           ?? string.Empty;
            CurrentPhaseIndex      = currentPhaseIndex;
            TotalPhases            = totalPhases;
            CurrentPhaseId         = currentPhaseId     ?? string.Empty;
            CurrentBehaviorId      = currentBehaviorId  ?? string.Empty;
            EffectiveDamage        = effectiveDamage;
            EffectiveCooldownTicks = effectiveCooldownTicks;
            StartedAtTicks         = startedAtTicks;
            TimestampTicks         = timestampTicks;
            IsCompleted            = isCompleted;
        }

        public bool Equals(BossSnapshot other)
            => string.Equals(BossId,            other.BossId,            StringComparison.Ordinal) &&
               string.Equals(TargetId,          other.TargetId,          StringComparison.Ordinal) &&
               string.Equals(CurrentPhaseId,    other.CurrentPhaseId,    StringComparison.Ordinal) &&
               string.Equals(CurrentBehaviorId, other.CurrentBehaviorId, StringComparison.Ordinal) &&
               CurrentPhaseIndex      == other.CurrentPhaseIndex &&
               TotalPhases            == other.TotalPhases       &&
               EffectiveDamage        == other.EffectiveDamage   &&
               EffectiveCooldownTicks == other.EffectiveCooldownTicks &&
               StartedAtTicks         == other.StartedAtTicks    &&
               TimestampTicks         == other.TimestampTicks    &&
               IsCompleted            == other.IsCompleted;

        public override bool Equals(object obj) => obj is BossSnapshot o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = BossId   != null ? StringComparer.Ordinal.GetHashCode(BossId)   : 0;
                h = (h * 397) ^ (TargetId != null ? StringComparer.Ordinal.GetHashCode(TargetId) : 0);
                h = (h * 397) ^ CurrentPhaseIndex;
                h = (h * 397) ^ TotalPhases;
                h = (h * 397) ^ (CurrentPhaseId    != null ? StringComparer.Ordinal.GetHashCode(CurrentPhaseId)    : 0);
                h = (h * 397) ^ (CurrentBehaviorId != null ? StringComparer.Ordinal.GetHashCode(CurrentBehaviorId) : 0);
                h = (h * 397) ^ EffectiveDamage;
                h = (h * 397) ^ EffectiveCooldownTicks.GetHashCode();
                h = (h * 397) ^ StartedAtTicks.GetHashCode();
                h = (h * 397) ^ TimestampTicks.GetHashCode();
                h = (h * 397) ^ (IsCompleted ? 1 : 0);
                return h;
            }
        }

        public override string ToString()
            => "BossSnapshot(" + BossId + "/" + TargetId +
               " phase[" + CurrentPhaseIndex + "/" + TotalPhases + "]=" + CurrentPhaseId +
               " behavior=" + CurrentBehaviorId +
               " dmg=" + EffectiveDamage +
               " cd="  + EffectiveCooldownTicks +
               (IsCompleted ? " DONE" : "") +
               " @" + TimestampTicks + ")";
    }
}
