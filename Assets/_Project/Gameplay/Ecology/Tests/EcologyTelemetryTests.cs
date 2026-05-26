using System;
using ChaosWorld.Data.Runtime;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Ecology.Tests
{
    [TestFixture]
    public sealed class EcologyTelemetryTests
    {
        [Test]
        public void Empty_IsAllZero()
        {
            var t = EcologyTelemetry.Empty;
            Assert.IsTrue(t.IsEmpty);
            Assert.AreEqual(0L, t.KillCount);
            Assert.AreEqual(0L, t.ResourceMined);
            Assert.AreEqual(0L, t.NpcKilled);
            Assert.AreEqual(0L, t.BlocksPlaced);
            Assert.AreEqual(0L, t.Total);
        }

        [Test]
        public void Ctor_RejectsNegativeFields()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new EcologyTelemetry(killCount:     -1L));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EcologyTelemetry(resourceMined: -1L));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EcologyTelemetry(npcKilled:     -1L));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EcologyTelemetry(blocksPlaced:  -1L));
        }

        [Test]
        public void Get_RoutesToCorrectField()
        {
            var t = new EcologyTelemetry(11L, 22L, 33L, 44L);
            Assert.AreEqual(11L, t.Get(EcologyKind.MonsterKilled));
            Assert.AreEqual(22L, t.Get(EcologyKind.ResourceMined));
            Assert.AreEqual(33L, t.Get(EcologyKind.NpcKilled));
            Assert.AreEqual(44L, t.Get(EcologyKind.BlocksPlaced));
            Assert.AreEqual(11L + 22L + 33L + 44L, t.Total);
        }

        [Test]
        public void Add_GrowsTheCorrectField_AndIsImmutable()
        {
            var t  = new EcologyTelemetry(killCount: 10L);
            var t2 = t.Add(EcologyKind.MonsterKilled, 5L);

            Assert.AreEqual(10L, t.KillCount,  "original telemetry is immutable");
            Assert.AreEqual(15L, t2.KillCount, "added five to MonsterKilled");

            var t3 = t2.Add(EcologyKind.ResourceMined, 7L);
            Assert.AreEqual(15L, t3.KillCount);
            Assert.AreEqual( 7L, t3.ResourceMined);
        }

        [Test]
        public void Add_ZeroAmount_IsANoOp()
        {
            var t  = new EcologyTelemetry(killCount: 10L);
            var t2 = t.Add(EcologyKind.MonsterKilled, 0L);
            Assert.AreEqual(t, t2);
        }

        [Test]
        public void Add_RejectsNegativeAmount_NoRecovery()
        {
            var t = EcologyTelemetry.Empty;
            Assert.Throws<ArgumentOutOfRangeException>(() => t.Add(EcologyKind.MonsterKilled, -1L));
        }

        [Test]
        public void FromState_PreservesAllFields_AndWidensIntToLong()
        {
            var state = new WorldEcologyState(
                killCount:     11,
                resourceMined: 22,
                npcKilled:     33,
                blocksPlaced:  44);

            var t = EcologyTelemetry.FromState(state);
            Assert.AreEqual(11L, t.KillCount);
            Assert.AreEqual(22L, t.ResourceMined);
            Assert.AreEqual(33L, t.NpcKilled);
            Assert.AreEqual(44L, t.BlocksPlaced);
        }

        [Test]
        public void FromState_RejectsNullState()
        {
            Assert.Throws<ArgumentNullException>(() => EcologyTelemetry.FromState(null));
        }

        [Test]
        public void Equality_IsFieldwise()
        {
            var a = new EcologyTelemetry(1L, 2L, 3L, 4L);
            var b = new EcologyTelemetry(1L, 2L, 3L, 4L);
            var c = new EcologyTelemetry(1L, 2L, 3L, 5L);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.AreNotEqual(a, c);
        }
    }
}
