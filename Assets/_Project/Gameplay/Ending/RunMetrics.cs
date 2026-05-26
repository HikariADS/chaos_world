using System;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// The eleven canonical run-summary metrics, exactly the list the
    /// spec calls out. Five originate from <see cref="TelemetryState"/>,
    /// four from <see cref="WorldEcologyState"/>, plus
    /// <see cref="BossesDefeated"/> and <see cref="TimeTicks"/>.
    ///
    /// Counters from Data.Runtime arrive as <see cref="int"/>; this
    /// struct widens them to <see cref="long"/> because the run can run
    /// long enough for telemetry to exceed <c>int.MaxValue</c>.
    /// </summary>
    [Serializable]
    public readonly struct RunMetrics : IEquatable<RunMetrics>
    {
        // Combat (from TelemetryState)
        public readonly long DamageDealt;
        public readonly long DamageTaken;
        public readonly long MagicDealt;
        public readonly long Parries;
        public readonly long DashCount;

        // World (from WorldEcologyState)
        public readonly long MonsterKilled;
        public readonly long ResourceMined;
        public readonly long NpcKilled;
        public readonly long BlocksPlaced;

        // Misc
        public readonly int  BossesDefeated;
        public readonly long TimeTicks;

        public RunMetrics(
            long damageDealt,
            long damageTaken,
            long magicDealt,
            long parries,
            long dashCount,
            long monsterKilled,
            long resourceMined,
            long npcKilled,
            long blocksPlaced,
            int  bossesDefeated,
            long timeTicks)
        {
            if (damageDealt    < 0) throw new ArgumentOutOfRangeException(nameof(damageDealt));
            if (damageTaken    < 0) throw new ArgumentOutOfRangeException(nameof(damageTaken));
            if (magicDealt     < 0) throw new ArgumentOutOfRangeException(nameof(magicDealt));
            if (parries        < 0) throw new ArgumentOutOfRangeException(nameof(parries));
            if (dashCount      < 0) throw new ArgumentOutOfRangeException(nameof(dashCount));
            if (monsterKilled  < 0) throw new ArgumentOutOfRangeException(nameof(monsterKilled));
            if (resourceMined  < 0) throw new ArgumentOutOfRangeException(nameof(resourceMined));
            if (npcKilled      < 0) throw new ArgumentOutOfRangeException(nameof(npcKilled));
            if (blocksPlaced   < 0) throw new ArgumentOutOfRangeException(nameof(blocksPlaced));
            if (bossesDefeated < 0) throw new ArgumentOutOfRangeException(nameof(bossesDefeated));
            if (timeTicks      < 0) throw new ArgumentOutOfRangeException(nameof(timeTicks));

            DamageDealt    = damageDealt;
            DamageTaken    = damageTaken;
            MagicDealt     = magicDealt;
            Parries        = parries;
            DashCount      = dashCount;
            MonsterKilled  = monsterKilled;
            ResourceMined  = resourceMined;
            NpcKilled      = npcKilled;
            BlocksPlaced   = blocksPlaced;
            BossesDefeated = bossesDefeated;
            TimeTicks      = timeTicks;
        }

        public static readonly RunMetrics Empty = default;

        /// <summary>
        /// Adapter: build the canonical 11-metric struct from the
        /// Data.Runtime DTOs + the loose passthrough counters Bootstrap
        /// gathers from the Boss / Ending modules.
        /// </summary>
        public static RunMetrics From(
            TelemetryState    telemetry,
            WorldEcologyState ecology,
            int               bossesDefeated,
            long              timeTicks)
        {
            if (telemetry == null) throw new ArgumentNullException(nameof(telemetry));
            if (ecology   == null) throw new ArgumentNullException(nameof(ecology));

            return new RunMetrics(
                damageDealt:    telemetry.DamageDealt,
                damageTaken:    telemetry.DamageTaken,
                magicDealt:     telemetry.MagicDealt,
                parries:        telemetry.Parries,
                dashCount:      telemetry.DashCount,
                monsterKilled:  ecology.KillCount,
                resourceMined:  ecology.ResourceMined,
                npcKilled:      ecology.NpcKilled,
                blocksPlaced:   ecology.BlocksPlaced,
                bossesDefeated: bossesDefeated,
                timeTicks:      timeTicks);
        }

        public bool Equals(RunMetrics other)
            => DamageDealt    == other.DamageDealt    &&
               DamageTaken    == other.DamageTaken    &&
               MagicDealt     == other.MagicDealt     &&
               Parries        == other.Parries        &&
               DashCount      == other.DashCount      &&
               MonsterKilled  == other.MonsterKilled  &&
               ResourceMined  == other.ResourceMined  &&
               NpcKilled      == other.NpcKilled      &&
               BlocksPlaced   == other.BlocksPlaced   &&
               BossesDefeated == other.BossesDefeated &&
               TimeTicks      == other.TimeTicks;

        public override bool Equals(object obj) => obj is RunMetrics m && Equals(m);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = DamageDealt.GetHashCode();
                h = (h * 397) ^ DamageTaken.GetHashCode();
                h = (h * 397) ^ MagicDealt.GetHashCode();
                h = (h * 397) ^ Parries.GetHashCode();
                h = (h * 397) ^ DashCount.GetHashCode();
                h = (h * 397) ^ MonsterKilled.GetHashCode();
                h = (h * 397) ^ ResourceMined.GetHashCode();
                h = (h * 397) ^ NpcKilled.GetHashCode();
                h = (h * 397) ^ BlocksPlaced.GetHashCode();
                h = (h * 397) ^ BossesDefeated;
                h = (h * 397) ^ TimeTicks.GetHashCode();
                return h;
            }
        }
    }
}
