using System;
using NUnit.Framework;
using ChaosWorld.Gameplay.Combat;

namespace ChaosWorld.Gameplay.Combat.Tests
{
    public sealed class CooldownTests
    {
        [Test]
        public void Ready_IsAlwaysReady()
        {
            var cd = Cooldown.Ready;
            Assert.IsTrue (cd.IsReady(0L));
            Assert.IsTrue (cd.IsReady(long.MaxValue));
            Assert.AreEqual(0L, cd.Remaining(0L));
        }

        [Test]
        public void TriggerAt_ExpiresAtNowPlusDuration()
        {
            var cd = Cooldown.TriggerAt(now: 100L, durationTicks: 50L);
            Assert.AreEqual(150L, cd.ExpiresAtTicks);
            Assert.IsFalse(cd.IsReady(149L));
            Assert.IsTrue (cd.IsReady(150L));
            Assert.IsTrue (cd.IsReady(200L));
        }

        [Test]
        public void Remaining_NeverNegative()
        {
            var cd = Cooldown.TriggerAt(now: 100L, durationTicks: 50L);
            Assert.AreEqual(50L, cd.Remaining(100L));
            Assert.AreEqual(25L, cd.Remaining(125L));
            Assert.AreEqual(0L,  cd.Remaining(150L));
            Assert.AreEqual(0L,  cd.Remaining(9_999L));
        }

        [Test]
        public void TriggerAt_NegativeDuration_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Cooldown.TriggerAt(now: 100L, durationTicks: -1L));
        }

        [Test]
        public void TriggerAt_ZeroDuration_IsImmediatelyReady()
        {
            var cd = Cooldown.TriggerAt(now: 100L, durationTicks: 0L);
            Assert.IsTrue(cd.IsReady(100L));
        }

        [Test]
        public void Equality_ByExpiry()
        {
            var a = new Cooldown(100L);
            var b = new Cooldown(100L);
            var c = new Cooldown(101L);
            Assert.AreEqual(a, b);
            Assert.IsTrue (a == b);
            Assert.AreNotEqual(a, c);
            Assert.IsTrue (a != c);
        }
    }

    public sealed class CombatClockTests
    {
        [Test]
        public void StartsAtZero()
        {
            var c = new CombatClock();
            Assert.AreEqual(0L, c.TimeTicks);
        }

        [Test]
        public void AdvanceTicks_Accumulates()
        {
            var c = new CombatClock();
            c.AdvanceTicks(10L);
            c.AdvanceTicks(15L);
            Assert.AreEqual(25L, c.TimeTicks);
        }

        [Test]
        public void AdvanceTicks_Negative_Throws()
        {
            var c = new CombatClock();
            Assert.Throws<ArgumentOutOfRangeException>(() => c.AdvanceTicks(-1L));
        }

        [Test]
        public void Reset_SetsToValue()
        {
            var c = new CombatClock();
            c.AdvanceTicks(100L);
            c.Reset(20L);
            Assert.AreEqual(20L, c.TimeTicks);
        }
    }
}
