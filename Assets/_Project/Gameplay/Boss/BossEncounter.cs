using System;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// One active engagement between an <see cref="IBoss"/> and an
    /// <see cref="IBossTarget"/>. Mutable on the inside, observation-only
    /// on the outside: every state advance goes through
    /// <see cref="BossRuntime"/>, which is the only caller of the
    /// internal mutators here.
    ///
    /// The encounter caches the <see cref="BossMemory"/> snapshot taken
    /// at <see cref="BossRuntime.StartEncounter"/> so <see cref="BossRuntime.Complete"/>
    /// can derive a deterministic <see cref="BossReward"/> at the end
    /// without taking memory again.
    /// </summary>
    public sealed class BossEncounter
    {
        public IBoss        Boss               { get; }
        public IBossTarget  Target             { get; }
        public BossMemory   Memory             { get; }
        public int          CurrentPhaseIndex  { get; private set; }
        public BossBehavior CurrentBehavior    { get; private set; }
        public long         StartedAtTicks     { get; }
        public long         LastUpdatedAtTicks { get; private set; }
        public bool         IsCompleted        { get; private set; }

        public BossPhase CurrentPhase => Boss.Definition.Phases[CurrentPhaseIndex];

        public bool IsFinalPhase
            => CurrentPhaseIndex == Boss.Definition.Phases.Count - 1;

        internal BossEncounter(
            IBoss       boss,
            IBossTarget target,
            in BossMemory memory,
            long        timestampTicks)
        {
            Boss               = boss   ?? throw new ArgumentNullException(nameof(boss));
            Target             = target ?? throw new ArgumentNullException(nameof(target));
            Memory             = memory;
            CurrentPhaseIndex  = 0;
            CurrentBehavior    = boss.Definition.GetBehavior(boss.Definition.Phases[0].BehaviorId);
            StartedAtTicks     = timestampTicks;
            LastUpdatedAtTicks = timestampTicks;
            IsCompleted        = false;
        }

        // -----------------------------------------------------------------
        // Effective stats (phase multipliers applied to behavior baselines)
        // -----------------------------------------------------------------

        public int EffectiveDamage
        {
            get
            {
                var v = (CurrentBehavior.BaseDamage * CurrentPhase.DamageMultiplierPercent) / 100;
                return v < 0 ? 0 : v;
            }
        }

        public long EffectiveCooldownTicks
        {
            get
            {
                var v = (CurrentBehavior.BaseCooldownTicks * CurrentPhase.CooldownMultiplierPercent) / 100;
                return v < 0L ? 0L : v;
            }
        }

        // -----------------------------------------------------------------
        // Snapshot
        // -----------------------------------------------------------------

        public BossSnapshot Snapshot(long timestampTicks)
            => new BossSnapshot(
                bossId:                 Boss.Definition.Id,
                targetId:               Target.TargetId,
                currentPhaseIndex:      CurrentPhaseIndex,
                totalPhases:            Boss.Definition.Phases.Count,
                currentPhaseId:         CurrentPhase.Id,
                currentBehaviorId:      CurrentBehavior.Id,
                effectiveDamage:        EffectiveDamage,
                effectiveCooldownTicks: EffectiveCooldownTicks,
                startedAtTicks:         StartedAtTicks,
                timestampTicks:         timestampTicks,
                isCompleted:            IsCompleted);

        // -----------------------------------------------------------------
        // Internal mutators (BossRuntime is the only caller)
        // -----------------------------------------------------------------

        internal bool Advance(long timestampTicks)
        {
            if (IsCompleted)    return false;
            if (IsFinalPhase)   return false;

            CurrentPhaseIndex++;
            CurrentBehavior    = Boss.Definition.GetBehavior(CurrentPhase.BehaviorId);
            LastUpdatedAtTicks = timestampTicks;
            return true;
        }

        internal void MarkComplete(long timestampTicks)
        {
            IsCompleted        = true;
            LastUpdatedAtTicks = timestampTicks;
        }

        public override string ToString()
            => "Encounter(" + Boss.Definition.Id + " vs " + Target.TargetId +
               " phase[" + CurrentPhaseIndex + "/" + Boss.Definition.Phases.Count + "]=" + CurrentPhase.Id +
               (IsCompleted ? " DONE" : "") + ")";
    }
}
