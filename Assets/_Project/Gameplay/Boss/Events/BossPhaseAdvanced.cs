using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Boss.Events
{
    /// <summary>
    /// Published by <see cref="BossRuntime.AdvancePhase"/> whenever the
    /// encounter actually moves forward (a redundant call that's already
    /// on the final phase, or against an unknown target, is a silent
    /// no-op and emits nothing).
    /// </summary>
    [Serializable]
    public readonly struct BossPhaseAdvanced : IEvent
    {
        public readonly string BossId;
        public readonly string TargetId;
        public readonly int    PreviousPhaseIndex;
        public readonly string PreviousPhaseId;
        public readonly int    CurrentPhaseIndex;
        public readonly string CurrentPhaseId;
        public readonly string CurrentBehaviorId;
        public readonly long   TimestampTicks;

        public BossPhaseAdvanced(
            string bossId,
            string targetId,
            int    previousPhaseIndex,
            string previousPhaseId,
            int    currentPhaseIndex,
            string currentPhaseId,
            string currentBehaviorId,
            long   timestampTicks)
        {
            BossId             = bossId            ?? string.Empty;
            TargetId           = targetId          ?? string.Empty;
            PreviousPhaseIndex = previousPhaseIndex;
            PreviousPhaseId    = previousPhaseId   ?? string.Empty;
            CurrentPhaseIndex  = currentPhaseIndex;
            CurrentPhaseId     = currentPhaseId    ?? string.Empty;
            CurrentBehaviorId  = currentBehaviorId ?? string.Empty;
            TimestampTicks     = timestampTicks;
        }

        public override string ToString()
            => "BossPhaseAdvanced(" + BossId + "/" + TargetId +
               " " + PreviousPhaseIndex + ":" + PreviousPhaseId +
               " → " + CurrentPhaseIndex + ":" + CurrentPhaseId +
               " (" + CurrentBehaviorId + ")" +
               " @" + TimestampTicks + ")";
    }
}
