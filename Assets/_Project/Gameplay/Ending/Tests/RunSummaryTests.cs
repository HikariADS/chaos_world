using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Ending.Tests
{
    public class RunSummaryTests
    {
        [Test]
        public void Adaptation_RejectsNegativeFields()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunBossAdaptation(-1, 0, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunBossAdaptation( 0, -1, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunBossAdaptation( 0, 0, -1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunBossAdaptation( 0, 0, 0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunBossAdaptation( 0, 0, 0, 0, -1));
        }

        [Test]
        public void Adaptation_RejectsBadSums()
        {
            // Sum must be 0 or 100.
            Assert.Throws<ArgumentException>(() => new RunBossAdaptation(1, 0, 0, 0, 0));
            Assert.Throws<ArgumentException>(() => new RunBossAdaptation(50, 50, 50, 0, 0));
        }

        [Test]
        public void Adaptation_AcceptsNeutralAndValid()
        {
            Assert.DoesNotThrow(() => new RunBossAdaptation(0, 0, 0, 0, 0));
            Assert.DoesNotThrow(() => new RunBossAdaptation(40, 20, 10, 20, 10));
            Assert.IsTrue (RunBossAdaptation.Neutral.IsNeutral);
            Assert.AreEqual(100, new RunBossAdaptation(40, 20, 10, 20, 10).Total);
        }

        [Test]
        public void BossMemory_RejectsNegativeFields()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunBossMemory(-1, 0, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new RunBossMemory(0, -1, 0, 0, 0));
        }

        [Test]
        public void BossMemory_Empty_IsZero()
        {
            Assert.IsTrue(RunBossMemory.Empty.IsEmpty);
            Assert.AreEqual(0L, RunBossMemory.Empty.Total);
        }

        [Test]
        public void BossEcho_EmptyDetectedCorrectly()
        {
            Assert.IsTrue(RunBossEcho.Empty.IsEmpty);
            Assert.IsFalse(new RunBossEcho("x", RunBossAdaptation.Neutral, "weapon.x").IsEmpty);
        }

        [Test]
        public void WorldDelta_RejectsNegativeFields()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldDelta(0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldDelta(0,  0, -1));
        }

        [Test]
        public void WorldSnapshot_FromDelta_CopiesFields()
        {
            var d = new WorldDelta(seed: 7, ticksElapsed: 999, modifiedChunkCount: 42);
            var s = WorldSnapshot.FromDelta(d);
            Assert.AreEqual(7,    s.Seed);
            Assert.AreEqual(999L, s.TicksElapsed);
            Assert.AreEqual(42,   s.ModifiedChunkCount);
        }

        [Test]
        public void EndingReward_RejectsBadValues()
        {
            Assert.Throws<ArgumentException>          (() => new EndingReward(null, 0, "w", RunBossEcho.Empty));
            Assert.Throws<ArgumentException>          (() => new EndingReward("",   0, "w", RunBossEcho.Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EndingReward("Title", -1L, "w", RunBossEcho.Empty));
        }

        [Test]
        public void EndingReward_Equality()
        {
            var a = new EndingReward("Title", 100, "w", RunBossEcho.Empty);
            var b = new EndingReward("Title", 100, "w", RunBossEcho.Empty);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());

            var c = new EndingReward("Other", 100, "w", RunBossEcho.Empty);
            Assert.AreNotEqual(a, c);
        }

        [Test]
        public void RunSummary_Passthroughs_MatchReward()
        {
            var reward = new EndingReward("Title", 42, "weapon.x", RunBossEcho.Empty);
            var summary = new RunSummary(reward, RunMetrics.Empty, WorldSnapshot.Empty, 99);
            Assert.AreEqual("Title",   summary.Title);
            Assert.AreEqual(42L,       summary.Score);
            Assert.AreEqual("weapon.x", summary.WeaponProfileId);
            Assert.AreEqual(RunBossEcho.Empty, summary.Echo);
        }

        [Test]
        public void EndingCondition_RejectsBadInputs()
        {
            Assert.Throws<ArgumentException>          (() => new EndingCondition(null, 0, 0));
            Assert.Throws<ArgumentException>          (() => new EndingCondition("",   0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EndingCondition("b", -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EndingCondition("b",  0, -1));
        }

        [Test]
        public void RunMetrics_From_AdaptsDataDTOs()
        {
            var t = new ChaosWorld.Data.Runtime.TelemetryState(10, 20, 30, 40, 50);
            var e = new ChaosWorld.Data.Runtime.WorldEcologyState(1, 2, 3, 4);
            var m = RunMetrics.From(t, e, bossesDefeated: 7, timeTicks: 999);

            Assert.AreEqual(10L, m.DamageDealt);
            Assert.AreEqual(50L, m.DashCount);
            Assert.AreEqual(1L,  m.MonsterKilled);
            Assert.AreEqual(4L,  m.BlocksPlaced);
            Assert.AreEqual(7,   m.BossesDefeated);
            Assert.AreEqual(999L, m.TimeTicks);
        }

        [Test]
        public void RunMetrics_From_RejectsNulls()
        {
            Assert.Throws<ArgumentNullException>(() => RunMetrics.From(null, ChaosWorld.Data.Runtime.WorldEcologyState.Empty, 0, 0));
            Assert.Throws<ArgumentNullException>(() => RunMetrics.From(ChaosWorld.Data.Runtime.TelemetryState.Empty, null, 0, 0));
        }
    }
}
