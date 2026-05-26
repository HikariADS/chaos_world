using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct EnemyKilled : IEvent
    {
        public readonly string EnemyId;
        public readonly int    Damage;
        public readonly float  AtX;
        public readonly float  AtY;
        public readonly long   AtUtcTicks;

        public EnemyKilled(string enemyId, int damage, float atX, float atY, DateTime atUtc)
        {
            EnemyId    = enemyId ?? string.Empty;
            Damage     = damage;
            AtX        = atX;
            AtY        = atY;
            AtUtcTicks = atUtc.ToUniversalTime().Ticks;
        }

        public DateTime AtUtc => new DateTime(AtUtcTicks, DateTimeKind.Utc);

        public override string ToString()
            => "EnemyKilled(enemyId=" + EnemyId + ", damage=" + Damage +
               ", at=(" + AtX + "," + AtY + "))";
    }
}
