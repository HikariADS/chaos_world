using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Pure helpers translating a <see cref="IRunSource"/> projection
    /// into the <see cref="EndingReward"/> + <see cref="RunSummary"/>
    /// pair. No state, no I/O, no <see cref="System.Random"/>, no
    /// floats — every output is reproducible from inputs alone.
    ///
    /// Two responsibilities split into helpers so each can be tested
    /// independently:
    ///
    ///   • <see cref="ResolveTitle"/> — picks the narrative title
    ///     from the dominant world-axis count (kill / mine / npc-kill
    ///     / blocks). Falls back to "The Wanderer" when every count is
    ///     zero. Ties broken by the catalogue order
    ///     (Slayer ≻ Prospector ≻ Tyrant ≻ Architect).
    ///
    ///   • <see cref="ResolveScore"/> — weighted integer sum of the
    ///     run metrics. Negative subtotals are clamped to 0.
    ///
    /// The composite <see cref="ResolveReward"/> /
    /// <see cref="ResolveSummary"/> calls just glue these together.
    /// </summary>
    public sealed class EndingResolver
    {
        // ---- Title catalogue --------------------------------------------

        public const string TitleSlayer     = "The Slayer";
        public const string TitleProspector = "The Prospector";
        public const string TitleTyrant     = "The Tyrant";
        public const string TitleArchitect  = "The Architect";
        public const string TitleWanderer   = "The Wanderer";

        // ---- Score weights ----------------------------------------------
        // Public + const so tests (and ARCHITECTURE.md) can quote them.

        public const long ScoreWeightDamageDealt    =  1L;
        public const long ScoreWeightMagicDealt     =  2L;
        public const long ScoreWeightParry          = 10L;
        public const long ScoreWeightDash           =  1L;
        public const long ScoreWeightMonsterKilled  = 20L;
        public const long ScoreWeightResourceMined  =  5L;
        public const long ScoreWeightBlocksPlaced   =  1L;
        public const long ScoreWeightBossDefeated   = 500L;
        public const long ScoreWeightDamageTaken    =  1L;   // negative contribution
        public const long ScoreWeightNpcKilled      = 10L;   // negative contribution

        // -----------------------------------------------------------------
        // Title.
        // -----------------------------------------------------------------

        /// <summary>
        /// Pick a title from <paramref name="metrics"/>. Argmax over
        /// (monster_killed, resource_mined, npc_killed, blocks_placed);
        /// ties resolve in the catalogue order written above; if every
        /// axis is zero the run was a tour and we return the wanderer.
        /// </summary>
        public string ResolveTitle(in RunMetrics metrics)
        {
            long monster   = metrics.MonsterKilled;
            long mined     = metrics.ResourceMined;
            long npc       = metrics.NpcKilled;
            long blocks    = metrics.BlocksPlaced;

            if (monster == 0 && mined == 0 && npc == 0 && blocks == 0)
                return TitleWanderer;

            // Catalogue order = tiebreak priority.
            long best       = monster;
            string title    = TitleSlayer;
            if (mined  > best) { best = mined;  title = TitleProspector; }
            if (npc    > best) { best = npc;    title = TitleTyrant;     }
            if (blocks > best) {                title = TitleArchitect;  }
            return title;
        }

        // -----------------------------------------------------------------
        // Score.
        // -----------------------------------------------------------------

        public long ResolveScore(in RunMetrics m)
        {
            long score = m.DamageDealt    * ScoreWeightDamageDealt
                       + m.MagicDealt     * ScoreWeightMagicDealt
                       + m.Parries        * ScoreWeightParry
                       + m.DashCount      * ScoreWeightDash
                       + m.MonsterKilled  * ScoreWeightMonsterKilled
                       + m.ResourceMined  * ScoreWeightResourceMined
                       + m.BlocksPlaced   * ScoreWeightBlocksPlaced
                       + (long)m.BossesDefeated * ScoreWeightBossDefeated
                       - m.DamageTaken    * ScoreWeightDamageTaken
                       - m.NpcKilled      * ScoreWeightNpcKilled;
            return score < 0L ? 0L : score;
        }

        // -----------------------------------------------------------------
        // Reward / Summary composition.
        // -----------------------------------------------------------------

        /// <summary>
        /// Produce the <see cref="EndingReward"/> alone — the title +
        /// score derived from metrics, plus the weapon-profile-id and
        /// boss-echo carried straight through from the source.
        /// </summary>
        public EndingReward ResolveReward(IRunSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            var metrics = RunMetrics.From(
                telemetry:      source.Telemetry,
                ecology:        source.Ecology,
                bossesDefeated: source.BossesDefeated,
                timeTicks:      source.TimeTicks);

            string title = ResolveTitle(in metrics);
            long   score = ResolveScore(in metrics);
            return new EndingReward(title, score, source.WeaponProfileId, source.BossEcho);
        }

        /// <summary>
        /// Produce the full <see cref="RunSummary"/> from the source.
        /// </summary>
        public RunSummary ResolveSummary(IRunSource source, long generatedAtTicks)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            var metrics = RunMetrics.From(
                telemetry:      source.Telemetry,
                ecology:        source.Ecology,
                bossesDefeated: source.BossesDefeated,
                timeTicks:      source.TimeTicks);

            string title = ResolveTitle(in metrics);
            long   score = ResolveScore(in metrics);
            var reward   = new EndingReward(title, score, source.WeaponProfileId, source.BossEcho);
            var snap     = WorldSnapshot.FromDelta(source.World);

            return new RunSummary(reward, metrics, snap, generatedAtTicks);
        }
    }
}
