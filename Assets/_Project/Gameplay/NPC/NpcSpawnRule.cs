using System;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Authored spawn rule for a single NPC archetype. Combines an
    /// authored base chance with two penalty channels:
    ///
    ///   • Affinity (per visitor) — friendlier NPCs are more likely
    ///     to appear for that visitor; very negative affinity drops the
    ///     chance toward zero. Handled in <see cref="NpcResolver.SpawnChancePercent"/>.
    ///
    ///   • Ecology pressure ("world remembers" — spec rule
    ///     "NPC killed → lower appearance"). Bootstrap reads the
    ///     <c>npcKilledCount</c> off the Ecology module and passes it
    ///     in as a long. The NPC module has zero compile-time knowledge
    ///     of Ecology types.
    ///
    /// Fields:
    ///   <see cref="NpcId"/>                  — which archetype this rule governs.
    ///   <see cref="BaseSpawnChancePercent"/> — authored base in <c>[0, 100]</c>.
    ///   <see cref="KillsBeforePenalty"/>     — kills tolerated before the penalty kicks in.
    ///   <see cref="PenaltyPerKillPercent"/>  — percentage points removed per kill past the threshold.
    /// </summary>
    [Serializable]
    public readonly struct NpcSpawnRule : IEquatable<NpcSpawnRule>
    {
        public readonly string NpcId;
        public readonly int    BaseSpawnChancePercent;
        public readonly long   KillsBeforePenalty;
        public readonly int    PenaltyPerKillPercent;

        public NpcSpawnRule(
            string npcId,
            int    baseSpawnChancePercent,
            long   killsBeforePenalty,
            int    penaltyPerKillPercent)
        {
            if (string.IsNullOrEmpty(npcId))
                throw new ArgumentException("npcId required", nameof(npcId));
            if (baseSpawnChancePercent < 0 || baseSpawnChancePercent > 100)
                throw new ArgumentOutOfRangeException(nameof(baseSpawnChancePercent), "must be in [0, 100]");
            if (killsBeforePenalty < 0)
                throw new ArgumentOutOfRangeException(nameof(killsBeforePenalty), "must be non-negative");
            if (penaltyPerKillPercent < 0)
                throw new ArgumentOutOfRangeException(nameof(penaltyPerKillPercent), "must be non-negative");

            NpcId                  = npcId;
            BaseSpawnChancePercent = baseSpawnChancePercent;
            KillsBeforePenalty     = killsBeforePenalty;
            PenaltyPerKillPercent  = penaltyPerKillPercent;
        }

        public bool Equals(NpcSpawnRule other)
            => string.Equals(NpcId, other.NpcId, StringComparison.Ordinal) &&
               BaseSpawnChancePercent == other.BaseSpawnChancePercent &&
               KillsBeforePenalty     == other.KillsBeforePenalty &&
               PenaltyPerKillPercent  == other.PenaltyPerKillPercent;

        public override bool Equals(object obj) => obj is NpcSpawnRule r && Equals(r);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = NpcId != null ? StringComparer.Ordinal.GetHashCode(NpcId) : 0;
                h = (h * 397) ^ BaseSpawnChancePercent;
                h = (h * 397) ^ KillsBeforePenalty.GetHashCode();
                h = (h * 397) ^ PenaltyPerKillPercent;
                return h;
            }
        }

        public override string ToString()
            => "SpawnRule(" + NpcId + " base=" + BaseSpawnChancePercent +
               "% kill≥" + KillsBeforePenalty + " penalty=" + PenaltyPerKillPercent + "%/kill)";
    }
}
