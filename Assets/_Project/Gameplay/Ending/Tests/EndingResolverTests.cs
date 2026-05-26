using System;
using NUnit.Framework;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Gameplay.Ending.Tests
{
    public class EndingResolverTests
    {
        private EndingResolver _resolver;

        [SetUp] public void Setup() => _resolver = new EndingResolver();

        // ----- Title resolution -----

        [Test]
        public void Title_NoActivity_Wanderer()
        {
            var m = RunMetrics.Empty;
            Assert.AreEqual(EndingResolver.TitleWanderer, _resolver.ResolveTitle(in m));
        }

        [Test]
        public void Title_MonstersDominant_Slayer()
        {
            var m = RunMetrics.From(
                telemetry: TelemetryState.Empty,
                ecology:   new WorldEcologyState(killCount: 50, resourceMined: 5, npcKilled: 1, blocksPlaced: 10),
                bossesDefeated: 0, timeTicks: 0);
            Assert.AreEqual(EndingResolver.TitleSlayer, _resolver.ResolveTitle(in m));
        }

        [Test]
        public void Title_ResourcesDominant_Prospector()
        {
            var m = RunMetrics.From(
                telemetry: TelemetryState.Empty,
                ecology:   new WorldEcologyState(killCount: 5, resourceMined: 50, npcKilled: 1, blocksPlaced: 10),
                bossesDefeated: 0, timeTicks: 0);
            Assert.AreEqual(EndingResolver.TitleProspector, _resolver.ResolveTitle(in m));
        }

        [Test]
        public void Title_NpcKillsDominant_Tyrant()
        {
            var m = RunMetrics.From(
                telemetry: TelemetryState.Empty,
                ecology:   new WorldEcologyState(killCount: 5, resourceMined: 5, npcKilled: 99, blocksPlaced: 5),
                bossesDefeated: 0, timeTicks: 0);
            Assert.AreEqual(EndingResolver.TitleTyrant, _resolver.ResolveTitle(in m));
        }

        [Test]
        public void Title_BlocksDominant_Architect()
        {
            var m = RunMetrics.From(
                telemetry: TelemetryState.Empty,
                ecology:   new WorldEcologyState(killCount: 5, resourceMined: 5, npcKilled: 1, blocksPlaced: 200),
                bossesDefeated: 0, timeTicks: 0);
            Assert.AreEqual(EndingResolver.TitleArchitect, _resolver.ResolveTitle(in m));
        }

        [Test]
        public void Title_TieResolvesByCatalogueOrder()
        {
            // monster == mined == npc == blocks == 10 → catalogue order picks Slayer first.
            var m = RunMetrics.From(
                telemetry: TelemetryState.Empty,
                ecology:   new WorldEcologyState(killCount: 10, resourceMined: 10, npcKilled: 10, blocksPlaced: 10),
                bossesDefeated: 0, timeTicks: 0);
            Assert.AreEqual(EndingResolver.TitleSlayer, _resolver.ResolveTitle(in m));
        }

        [Test]
        public void Title_TieBetweenProspectorAndNpc_PicksProspector()
        {
            // monster = 5, mined = 20, npc = 20, blocks = 0 → mined and npc tie at 20;
            // catalogue priority Slayer ≻ Prospector ≻ Tyrant ≻ Architect.
            var m = RunMetrics.From(
                telemetry: TelemetryState.Empty,
                ecology:   new WorldEcologyState(killCount: 5, resourceMined: 20, npcKilled: 20, blocksPlaced: 0),
                bossesDefeated: 0, timeTicks: 0);
            Assert.AreEqual(EndingResolver.TitleProspector, _resolver.ResolveTitle(in m));
        }

        // ----- Score -----

        [Test]
        public void Score_AllZero_Zero()
        {
            Assert.AreEqual(0L, _resolver.ResolveScore(in RunMetrics.Empty));
        }

        [Test]
        public void Score_NeverNegative()
        {
            // Pure damage-taken & npc-killed: subtotal goes hugely negative; output clamps to 0.
            var m = new RunMetrics(
                damageDealt: 0, damageTaken: 1_000_000,
                magicDealt: 0, parries: 0, dashCount: 0,
                monsterKilled: 0, resourceMined: 0, npcKilled: 1_000_000, blocksPlaced: 0,
                bossesDefeated: 0, timeTicks: 0);
            Assert.AreEqual(0L, _resolver.ResolveScore(in m));
        }

        [Test]
        public void Score_AppliesWeightsExactly()
        {
            // Per-axis isolated check, then sum.
            //   dmg=100   → 100   ×  1   =  100
            //   magic=50  →  50   ×  2   =  100
            //   parry=5   →   5   × 10   =   50
            //   dash=12   →  12   ×  1   =   12
            //   monster=3 →   3   × 20   =   60
            //   mined=10  →  10   ×  5   =   50
            //   blocks=7  →   7   ×  1   =    7
            //   bosses=2  →   2   ×500   = 1000
            //   total positive subtotal      = 1379
            //   minus dmgTaken=20 × 1        =  -20
            //   minus npcKilled=4  × 10      =  -40
            //   final = 1319
            var m = new RunMetrics(
                damageDealt: 100, damageTaken: 20,
                magicDealt: 50, parries: 5, dashCount: 12,
                monsterKilled: 3, resourceMined: 10, npcKilled: 4, blocksPlaced: 7,
                bossesDefeated: 2, timeTicks: 999);
            Assert.AreEqual(1319L, _resolver.ResolveScore(in m));
        }

        [Test]
        public void Score_BossWeightDominates()
        {
            // One boss alone outscores a maxed run of dashes / blocks
            var bossOnly = new RunMetrics(0, 0, 0, 0, 0, 0, 0, 0, 0, bossesDefeated: 1, timeTicks: 0);
            var grinderNoBoss = new RunMetrics(
                damageDealt: 0, damageTaken: 0,
                magicDealt: 0, parries: 0, dashCount: 100,
                monsterKilled: 0, resourceMined: 0, npcKilled: 0, blocksPlaced: 100,
                bossesDefeated: 0, timeTicks: 0);
            Assert.Greater(_resolver.ResolveScore(in bossOnly), _resolver.ResolveScore(in grinderNoBoss));
        }

        // ----- Reward composition (passthrough fields) -----

        [Test]
        public void ResolveReward_PassesWeaponProfileAndEchoThrough()
        {
            var source = new TestSource
            {
                Ecology  = new WorldEcologyState(killCount: 100),
                WeaponProfileId = "weapon.fire",
                BossEcho = new RunBossEcho(
                    "echo.boss.final",
                    new RunBossAdaptation(40, 20, 10, 20, 10),
                    "weapon.fire"),
            };

            var reward = _resolver.ResolveReward(source);

            Assert.AreEqual(EndingResolver.TitleSlayer, reward.Title);
            Assert.AreEqual("weapon.fire", reward.WeaponProfileId);
            Assert.AreEqual("echo.boss.final", reward.Echo.BehaviorId);
            Assert.AreEqual(new RunBossAdaptation(40, 20, 10, 20, 10), reward.Echo.Adaptation);
        }

        [Test]
        public void ResolveSummary_BuildsAllPieces()
        {
            var source = new TestSource
            {
                Telemetry = new TelemetryState(damageDealt: 100, damageTaken: 5, magicDealt: 10, parries: 1, dashCount: 4),
                Ecology   = new WorldEcologyState(killCount: 50, resourceMined: 30, npcKilled: 0, blocksPlaced: 5),
                BossesDefeated = 1,
                TimeTicks      = 12345,
                WeaponProfileId = "weapon.cold",
                World           = new WorldDelta(seed: 42, ticksElapsed: 12345, modifiedChunkCount: 7),
                BossEcho        = new RunBossEcho("echo.x", new RunBossAdaptation(20, 20, 20, 20, 20), "weapon.cold"),
            };

            var summary = _resolver.ResolveSummary(source, generatedAtTicks: 99999);

            Assert.AreEqual(EndingResolver.TitleSlayer, summary.Title);
            Assert.AreEqual("weapon.cold", summary.WeaponProfileId);
            Assert.AreEqual("echo.x", summary.Echo.BehaviorId);

            // Metrics roll-up.
            Assert.AreEqual(100L, summary.Metrics.DamageDealt);
            Assert.AreEqual(50L,  summary.Metrics.MonsterKilled);
            Assert.AreEqual(1,    summary.Metrics.BossesDefeated);
            Assert.AreEqual(12345L, summary.Metrics.TimeTicks);

            // World snapshot derived from delta.
            Assert.AreEqual(42,  summary.WorldSnapshot.Seed);
            Assert.AreEqual(7,   summary.WorldSnapshot.ModifiedChunkCount);
            Assert.AreEqual(12345L, summary.WorldSnapshot.TicksElapsed);

            Assert.AreEqual(99999L, summary.GeneratedAtTicks);
        }

        // ----- Determinism -----

        [Test]
        public void Determinism_RepeatedCallsAreIdentical()
        {
            var source = new TestSource
            {
                Telemetry      = new TelemetryState(50, 5, 25, 2, 7),
                Ecology        = new WorldEcologyState(20, 15, 1, 30),
                BossesDefeated = 2,
                TimeTicks      = 555,
                WeaponProfileId = "weapon.x",
                World          = new WorldDelta(1, 555, 3),
                BossEcho       = new RunBossEcho("e.1", RunBossAdaptation.Neutral, "weapon.x"),
            };

            var a = _resolver.ResolveSummary(source, 100);
            var b = _resolver.ResolveSummary(source, 100);
            Assert.AreEqual(a, b);
        }

        // ----- Argument validation -----

        [Test]
        public void NullArguments_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => _resolver.ResolveReward(null));
            Assert.Throws<ArgumentNullException>(() => _resolver.ResolveSummary(null, 0));
        }
    }
}
