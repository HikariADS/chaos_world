using NUnit.Framework;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Data.Tests
{
    public sealed class CounterStateTests
    {
        // ---------------- TelemetryState ----------------

        [Test]
        public void Telemetry_Empty_AllZeros()
        {
            var t = TelemetryState.Empty;

            Assert.AreEqual(0, t.DamageDealt);
            Assert.AreEqual(0, t.DamageTaken);
            Assert.AreEqual(0, t.MagicDealt);
            Assert.AreEqual(0, t.Parries);
            Assert.AreEqual(0, t.DashCount);
        }

        [Test]
        public void Telemetry_With_ProducesNewInstance_OriginalUnchanged()
        {
            var a = TelemetryState.Empty;
            var b = a.With(damageDealt: 10, parries: 3);

            Assert.AreNotSame(a, b);
            Assert.AreEqual(0,  a.DamageDealt);
            Assert.AreEqual(0,  a.Parries);
            Assert.AreEqual(10, b.DamageDealt);
            Assert.AreEqual(3,  b.Parries);
            Assert.AreEqual(0,  b.DamageTaken, "unmodified fields must carry over");
        }

        [Test]
        public void Telemetry_With_OnlyUpdatesSpecifiedField()
        {
            var a = new TelemetryState(damageDealt: 4, damageTaken: 8, magicDealt: 1, parries: 2, dashCount: 5);
            var b = a.With(dashCount: 9);

            Assert.AreEqual(4, b.DamageDealt);
            Assert.AreEqual(8, b.DamageTaken);
            Assert.AreEqual(1, b.MagicDealt);
            Assert.AreEqual(2, b.Parries);
            Assert.AreEqual(9, b.DashCount);
        }

        // ---------------- WorldEcologyState ----------------

        [Test]
        public void Ecology_Empty_AllZeros()
        {
            var e = WorldEcologyState.Empty;

            Assert.AreEqual(0, e.KillCount);
            Assert.AreEqual(0, e.ResourceMined);
            Assert.AreEqual(0, e.NpcKilled);
            Assert.AreEqual(0, e.BlocksPlaced);
        }

        [Test]
        public void Ecology_With_OnlyUpdatesSpecifiedField()
        {
            var a = new WorldEcologyState(killCount: 5, resourceMined: 20, npcKilled: 1, blocksPlaced: 42);
            var b = a.With(blocksPlaced: 100);

            Assert.AreEqual(5,   b.KillCount);
            Assert.AreEqual(20,  b.ResourceMined);
            Assert.AreEqual(1,   b.NpcKilled);
            Assert.AreEqual(100, b.BlocksPlaced);
            Assert.AreEqual(42,  a.BlocksPlaced, "original instance must be untouched");
        }

        // ---------------- StatsState ----------------

        [Test]
        public void Stats_Empty_AllZeros()
        {
            var s = StatsState.Empty;

            Assert.AreEqual(0, s.MaxHealth);
            Assert.AreEqual(0, s.AttackPower);
            Assert.AreEqual(0, s.Defense);
            Assert.AreEqual(0f, s.MoveSpeed);
            Assert.AreEqual(0f, s.CriticalChance);
            Assert.AreEqual(0, s.MagicPower);
        }

        [Test]
        public void Stats_With_ProducesNewInstance_WithMergedFields()
        {
            var a = new StatsState(maxHealth: 100, attackPower: 12, defense: 5, moveSpeed: 4.5f);
            var b = a.With(attackPower: 18, criticalChance: 0.25f);

            Assert.AreEqual(100,    b.MaxHealth);
            Assert.AreEqual(18,     b.AttackPower);
            Assert.AreEqual(5,      b.Defense);
            Assert.AreEqual(4.5f,   b.MoveSpeed);
            Assert.AreEqual(0.25f,  b.CriticalChance);
            Assert.AreEqual(12,     a.AttackPower, "original untouched");
        }
    }
}
