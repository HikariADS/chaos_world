using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Authored / Bootstrap-supplied predicate-record describing what
    /// caused the ending portal to spawn. The Ending module never
    /// computes the trigger itself — that's a Bootstrap subscription on
    /// <c>BossDefeated</c>. This struct just carries the "what + when"
    /// for telemetry, archival, and the <c>PortalSpawned</c> event.
    /// </summary>
    [Serializable]
    public readonly struct EndingCondition : IEquatable<EndingCondition>
    {
        public readonly string FinalBossId;
        public readonly int    BossesDefeated;
        public readonly long   TriggeredAtTicks;

        public EndingCondition(string finalBossId, int bossesDefeated, long triggeredAtTicks)
        {
            if (string.IsNullOrEmpty(finalBossId)) throw new ArgumentException("finalBossId required", nameof(finalBossId));
            if (bossesDefeated < 0)                throw new ArgumentOutOfRangeException(nameof(bossesDefeated), "must be non-negative");
            if (triggeredAtTicks < 0L)             throw new ArgumentOutOfRangeException(nameof(triggeredAtTicks), "must be non-negative");

            FinalBossId      = finalBossId;
            BossesDefeated   = bossesDefeated;
            TriggeredAtTicks = triggeredAtTicks;
        }

        public bool Equals(EndingCondition other)
            => string.Equals(FinalBossId, other.FinalBossId, StringComparison.Ordinal) &&
               BossesDefeated   == other.BossesDefeated &&
               TriggeredAtTicks == other.TriggeredAtTicks;

        public override bool Equals(object obj) => obj is EndingCondition c && Equals(c);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = FinalBossId != null ? StringComparer.Ordinal.GetHashCode(FinalBossId) : 0;
                h = (h * 397) ^ BossesDefeated;
                h = (h * 397) ^ TriggeredAtTicks.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "Condition(boss=" + FinalBossId + ", defeated=" + BossesDefeated +
               ", t=" + TriggeredAtTicks + ")";
    }
}
