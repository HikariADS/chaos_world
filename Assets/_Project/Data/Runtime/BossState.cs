using System;
using System.Collections.Generic;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// Boss-encounter state. Tracks which bosses have been defeated and any
    /// ongoing encounter context. Pure data. Schema versioning lives in the
    /// Save module.
    /// </summary>
    [Serializable]
    public sealed class BossState
    {
        public string               LastEncounteredId  { get; }
        public string               CurrentBossId      { get; }
        public int                  CurrentPhase       { get; }
        public int                  EncounterCount     { get; }
        public IReadOnlyList<string> DefeatedBossIds   { get; }

        public BossState(
            string               lastEncounteredId = null,
            string               currentBossId     = null,
            int                  currentPhase      = 0,
            int                  encounterCount    = 0,
            IReadOnlyList<string> defeatedBossIds  = null)
        {
            LastEncounteredId = lastEncounteredId ?? string.Empty;
            CurrentBossId     = currentBossId     ?? string.Empty;
            CurrentPhase      = currentPhase;
            EncounterCount    = encounterCount;
            DefeatedBossIds   = defeatedBossIds   ?? Array.Empty<string>();
        }

        public bool IsActiveEncounter => !string.IsNullOrEmpty(CurrentBossId);

        public static readonly BossState Empty = new BossState();

        public BossState With(
            string               lastEncounteredId = null,
            string               currentBossId     = null,
            int?                 currentPhase      = null,
            int?                 encounterCount    = null,
            IReadOnlyList<string> defeatedBossIds  = null)
            => new BossState(
                lastEncounteredId ?? LastEncounteredId,
                currentBossId     ?? CurrentBossId,
                currentPhase      ?? CurrentPhase,
                encounterCount    ?? EncounterCount,
                defeatedBossIds   ?? DefeatedBossIds);

        public override string ToString()
            => "Boss(current=" + (string.IsNullOrEmpty(CurrentBossId) ? "(none)" : CurrentBossId) +
               ", phase=" + CurrentPhase + ", encounters=" + EncounterCount +
               ", defeated=" + DefeatedBossIds.Count + ")";
    }
}
