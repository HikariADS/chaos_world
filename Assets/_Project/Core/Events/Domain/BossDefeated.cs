using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct BossDefeated : IEvent
    {
        public readonly string BossId;
        public readonly long   DurationTicks;
        public readonly int    DamageTaken;
        public readonly int    DeathCount;

        public BossDefeated(string bossId, TimeSpan duration, int damageTaken, int deathCount)
        {
            BossId        = bossId ?? string.Empty;
            DurationTicks = duration.Ticks;
            DamageTaken   = damageTaken;
            DeathCount    = deathCount;
        }

        public TimeSpan Duration => TimeSpan.FromTicks(DurationTicks);

        public override string ToString()
            => "BossDefeated(boss=" + BossId + ", duration=" + Duration +
               ", damageTaken=" + DamageTaken + ", deaths=" + DeathCount + ")";
    }
}
