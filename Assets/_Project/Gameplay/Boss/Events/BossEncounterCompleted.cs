using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Boss.Events
{
    /// <summary>
    /// Published by <see cref="BossRuntime.Complete"/> when an encounter
    /// is resolved successfully. Mirrors the
    /// <see cref="BossReward"/> the same call returns so subscribers can
    /// react without holding the caller's return value.
    ///
    /// <see cref="ChaosWorld.Core.Events.Domain.BossDefeated"/> is the
    /// *cross-cutting* counterpart published alongside this event — it
    /// lives in Core because it predates the Boss module and is what
    /// other systems (telemetry, achievements) already subscribe to.
    /// Boss publishes both so consumers can choose whichever shape they
    /// want.
    /// </summary>
    [Serializable]
    public readonly struct BossEncounterCompleted : IEvent
    {
        public readonly string BossId;
        public readonly string TargetId;
        public readonly string WeaponProfileId;
        public readonly int    Score;
        public readonly long   DurationTicks;
        public readonly long   TimestampTicks;

        public BossEncounterCompleted(
            string bossId,
            string targetId,
            string weaponProfileId,
            int    score,
            long   durationTicks,
            long   timestampTicks)
        {
            BossId          = bossId          ?? string.Empty;
            TargetId        = targetId        ?? string.Empty;
            WeaponProfileId = weaponProfileId ?? string.Empty;
            Score           = score;
            DurationTicks   = durationTicks;
            TimestampTicks  = timestampTicks;
        }

        public override string ToString()
            => "BossEncounterCompleted(" + BossId + "/" + TargetId +
               " profile=" + WeaponProfileId +
               " score="   + Score +
               " dur="     + DurationTicks +
               " @"        + TimestampTicks + ")";
    }
}
