using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Boss.Events
{
    /// <summary>
    /// Published by <see cref="BossRuntime.StartEncounter"/> once a fresh
    /// <see cref="BossEncounter"/> has been created and registered. Carries
    /// the opening phase / behavior so subscribers don't need to look the
    /// definition up.
    /// </summary>
    [Serializable]
    public readonly struct BossEncounterStarted : IEvent
    {
        public readonly string BossId;
        public readonly string TargetId;
        public readonly int    TotalPhases;
        public readonly string OpeningPhaseId;
        public readonly string OpeningBehaviorId;
        public readonly long   TimestampTicks;

        public BossEncounterStarted(
            string bossId,
            string targetId,
            int    totalPhases,
            string openingPhaseId,
            string openingBehaviorId,
            long   timestampTicks)
        {
            BossId            = bossId            ?? string.Empty;
            TargetId          = targetId          ?? string.Empty;
            TotalPhases       = totalPhases;
            OpeningPhaseId    = openingPhaseId    ?? string.Empty;
            OpeningBehaviorId = openingBehaviorId ?? string.Empty;
            TimestampTicks    = timestampTicks;
        }

        public override string ToString()
            => "BossEncounterStarted(" + BossId + "/" + TargetId +
               " phases=" + TotalPhases +
               " open="   + OpeningPhaseId + "→" + OpeningBehaviorId +
               " @"       + TimestampTicks + ")";
    }
}
