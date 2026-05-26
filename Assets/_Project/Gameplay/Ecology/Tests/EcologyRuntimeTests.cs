using System;
using System.Linq;
using ChaosWorld.Gameplay.Ecology.Events;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Ecology.Tests
{
    [TestFixture]
    public sealed class EcologyRuntimeTests
    {
        // ---------- Construction ----------

        [Test]
        public void Ctor_AllDefaults_UsesDefaultProfile()
        {
            var rt = new EcologyRuntime();
            Assert.IsNotNull(rt.Profile);
            Assert.AreEqual("default", rt.Profile.Id);
            Assert.IsNotNull(rt.Resolver);
            Assert.AreEqual(EcologyTelemetry.Empty, rt.Telemetry);
        }

        // ---------- Record: argument validation ----------

        [Test]
        public void Record_NullOrEmptyCategoryId_Throws()
        {
            var rt = new EcologyRuntime();
            Assert.Throws<ArgumentException>(() => rt.Record(EcologyKind.MonsterKilled, (string)null, 1L, 0L));
            Assert.Throws<ArgumentException>(() => rt.Record(EcologyKind.MonsterKilled, "",           1L, 0L));
        }

        [Test]
        public void Record_NegativeAmount_Throws_NoRecovery()
        {
            var rt = new EcologyRuntime();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                rt.Record(EcologyKind.MonsterKilled, "wolf", -1L, 0L));
        }

        [Test]
        public void Record_ZeroAmount_IsSilentNoOp()
        {
            var bus = new RecordingBus();
            var rt  = new EcologyRuntime(bus: bus);
            rt.Record(EcologyKind.MonsterKilled, "wolf", 0L, 0L);
            Assert.AreEqual(EcologyTelemetry.Empty,            rt.Telemetry);
            Assert.AreEqual(0,                                 bus.CountOf<EcologyRecorded>());
        }

        [Test]
        public void Record_NullSource_Throws()
        {
            var rt = new EcologyRuntime();
            Assert.Throws<ArgumentNullException>(() =>
                rt.Record(EcologyKind.MonsterKilled, (IEcologySource)null, 1L, 0L));
        }

        // ---------- Record: state mutation ----------

        [Test]
        public void Record_AccumulatesPerId_AndAggregates()
        {
            var rt = new EcologyRuntime();
            rt.Record(EcologyKind.MonsterKilled, "wolf",   10L, 0L);
            rt.Record(EcologyKind.MonsterKilled, "wolf",    5L, 0L);
            rt.Record(EcologyKind.MonsterKilled, "spider", 20L, 0L);
            rt.Record(EcologyKind.ResourceMined, "iron",   30L, 0L);

            Assert.AreEqual(35L, rt.Telemetry.KillCount,     "wolf(15) + spider(20)");
            Assert.AreEqual(30L, rt.Telemetry.ResourceMined);
            Assert.AreEqual( 0L, rt.Telemetry.NpcKilled);
            Assert.AreEqual( 0L, rt.Telemetry.BlocksPlaced);

            var snap = rt.Snapshot(99L);
            Assert.AreEqual(15L, snap.Get(EcologyKind.MonsterKilled, "wolf"));
            Assert.AreEqual(20L, snap.Get(EcologyKind.MonsterKilled, "spider"));
            Assert.AreEqual(30L, snap.Get(EcologyKind.ResourceMined, "iron"));
            Assert.AreEqual( 0L, snap.Get(EcologyKind.MonsterKilled, "ghost"), "unknown id reads zero");
        }

        [Test]
        public void Record_ViaSource_RoutesToCategoryId()
        {
            var rt   = new EcologyRuntime();
            var wolf = new TestSource("wolf");

            rt.Record(EcologyKind.MonsterKilled, wolf, 7L, 0L);

            Assert.AreEqual(7L, rt.Telemetry.KillCount);
            Assert.AreEqual(7L, rt.Snapshot(0L).Get(EcologyKind.MonsterKilled, "wolf"));
        }

        // ---------- Record: event publication ----------

        [Test]
        public void Record_NoBus_DoesNotPublish_AndStillRecords()
        {
            var rt = new EcologyRuntime();   // no bus
            rt.Record(EcologyKind.MonsterKilled, "wolf", 3L, 5L);
            Assert.AreEqual(3L, rt.Telemetry.KillCount);
            // No assertion on events — the runtime ran headless. Survives is enough.
        }

        [Test]
        public void Record_WithBus_PublishesRecorded()
        {
            var bus = new RecordingBus();
            var rt  = new EcologyRuntime(bus: bus);

            rt.Record(EcologyKind.MonsterKilled, "wolf", 4L, 99L);
            rt.Record(EcologyKind.MonsterKilled, "wolf", 1L, 100L);

            Assert.AreEqual(2, bus.CountOf<EcologyRecorded>());
            var events = bus.Of<EcologyRecorded>().ToArray();

            Assert.AreEqual(EcologyKind.MonsterKilled, events[0].Kind);
            Assert.AreEqual("wolf",                    events[0].CategoryId);
            Assert.AreEqual(4L,                        events[0].Amount);
            Assert.AreEqual(4L,                        events[0].RunningTotal);
            Assert.AreEqual(99L,                       events[0].TimestampTicks);

            Assert.AreEqual(1L, events[1].Amount);
            Assert.AreEqual(5L, events[1].RunningTotal, "running total accumulates per id");
            Assert.AreEqual(100L, events[1].TimestampTicks);
        }

        // ---------- Evaluate: per-id ("same monster", "same ore") ----------

        [Test]
        public void Evaluate_UnknownId_ReturnsNeutral()
        {
            var rt = new EcologyRuntime();
            Assert.AreEqual(EcologyModifier.Neutral, rt.Evaluate(EcologyKind.MonsterKilled, "ghost"));
        }

        [Test]
        public void Evaluate_KillManySameMonster_FewerSpawns_Stronger()
        {
            var rt = new EcologyRuntime();
            rt.Record(EcologyKind.MonsterKilled, "wolf",   60L, 0L);
            rt.Record(EcologyKind.MonsterKilled, "spider",  3L, 0L);

            // wolf is per-id: 60 ≥ 10 ≥ 50 → tiers 1 & 2 fire.
            var wolfMod = rt.Evaluate(EcologyKind.MonsterKilled, "wolf");
            Assert.AreEqual( 70, wolfMod.SpawnRatePercent);
            Assert.AreEqual(115, wolfMod.StrengthPercent);

            // spider hasn't crossed even the first tier (10).
            var spiderMod = rt.Evaluate(EcologyKind.MonsterKilled, "spider");
            Assert.AreEqual(EcologyModifier.Neutral, spiderMod);
        }

        [Test]
        public void Evaluate_MineSameOre_LowersDensity_PerId()
        {
            var rt = new EcologyRuntime();
            rt.Record(EcologyKind.ResourceMined, "iron", 250L, 0L);
            rt.Record(EcologyKind.ResourceMined, "gold",  10L, 0L);

            var iron = rt.Evaluate(EcologyKind.ResourceMined, "iron");
            // 250 → tiers 1 & 2 (-10 + -20) → 70
            Assert.AreEqual(70, iron.DensityPercent);

            var gold = rt.Evaluate(EcologyKind.ResourceMined, "gold");
            Assert.AreEqual(100, gold.DensityPercent, "gold below first threshold");
        }

        // ---------- EvaluateGlobal: aggregate ("kill many npc", "place many blocks") ----------

        [Test]
        public void EvaluateGlobal_KillManyNpc_LowersAppearance_Aggregate()
        {
            var rt = new EcologyRuntime();
            rt.Record(EcologyKind.NpcKilled, "merchant", 4L, 0L);
            rt.Record(EcologyKind.NpcKilled, "guard",    2L, 0L);
            // Aggregate = 6 → tier 1 (≥5) fires → -20 npc.
            var m = rt.EvaluateGlobal(EcologyKind.NpcKilled);
            Assert.AreEqual(80, m.NpcAppearancePercent);
        }

        [Test]
        public void EvaluateGlobal_PlaceManyBlocks_RaisesStructureChance_Aggregate()
        {
            var rt = new EcologyRuntime();
            rt.Record(EcologyKind.BlocksPlaced, "stone", 250L, 0L);
            rt.Record(EcologyKind.BlocksPlaced, "wood",  300L, 0L);
            // Aggregate = 550 → tiers 1 & 2 fire → +35 structure.
            var m = rt.EvaluateGlobal(EcologyKind.BlocksPlaced);
            Assert.AreEqual(135, m.StructureChancePercent);
        }

        // ---------- Snapshot: defensive copy ----------

        [Test]
        public void Snapshot_IsDeepCopy_NotAliased()
        {
            var rt = new EcologyRuntime();
            rt.Record(EcologyKind.MonsterKilled, "wolf", 10L, 0L);

            var snap = rt.Snapshot(5L);

            // Subsequent record does NOT mutate the snapshot's map.
            rt.Record(EcologyKind.MonsterKilled, "wolf", 100L, 6L);

            Assert.AreEqual( 10L, snap.Get(EcologyKind.MonsterKilled, "wolf"),
                "snapshot must be a defensive copy");
            Assert.AreEqual(110L, rt.Telemetry.KillCount,
                "runtime continues to accumulate after snapshot");
            Assert.AreEqual(5L, snap.TimestampTicks);
        }

        [Test]
        public void Snapshot_Aggregate_MatchesLiveTelemetry()
        {
            var rt = new EcologyRuntime();
            rt.Record(EcologyKind.MonsterKilled, "wolf", 3L, 0L);
            rt.Record(EcologyKind.ResourceMined, "iron", 4L, 0L);
            rt.Record(EcologyKind.NpcKilled,     "merchant", 5L, 0L);
            rt.Record(EcologyKind.BlocksPlaced,  "stone",    6L, 0L);

            var snap = rt.Snapshot(0L);
            Assert.AreEqual(rt.Telemetry, snap.Aggregate);
        }

        // ---------- "World remembers" ----------

        [Test]
        public void WorldRemembers_CountsOnlyGrow_AcrossManyRecords()
        {
            var rt = new EcologyRuntime();
            long total = 0L;
            for (int i = 0; i < 100; i++)
            {
                rt.Record(EcologyKind.MonsterKilled, "wolf", 1L, i);
                total++;
                Assert.AreEqual(total, rt.Telemetry.KillCount, "monotonic growth");
            }
        }

        // ---------- Determinism ----------

        [Test]
        public void Determinism_SameSequence_SameTelemetryAndModifier()
        {
            EcologyRuntime Build()
            {
                var r = new EcologyRuntime();
                r.Record(EcologyKind.MonsterKilled, "wolf",   13L, 0L);
                r.Record(EcologyKind.MonsterKilled, "spider", 27L, 1L);
                r.Record(EcologyKind.ResourceMined, "iron",   55L, 2L);
                r.Record(EcologyKind.NpcKilled,     "guard",   3L, 3L);
                r.Record(EcologyKind.BlocksPlaced,  "stone", 101L, 4L);
                return r;
            }

            var a = Build();
            var b = Build();

            Assert.AreEqual(a.Telemetry, b.Telemetry);
            Assert.AreEqual(a.Evaluate(EcologyKind.MonsterKilled, "wolf"),
                            b.Evaluate(EcologyKind.MonsterKilled, "wolf"));
            Assert.AreEqual(a.EvaluateGlobal(EcologyKind.BlocksPlaced),
                            b.EvaluateGlobal(EcologyKind.BlocksPlaced));
        }
    }
}
