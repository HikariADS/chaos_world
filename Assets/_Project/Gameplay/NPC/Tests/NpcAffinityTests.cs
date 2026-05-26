using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    public class NpcAffinityTests
    {
        // ----- Construction -----

        [Test]
        public void Default_IsNeutralAtZero()
        {
            var a = default(NpcAffinity);
            Assert.AreEqual(0, a.Value);
            Assert.IsTrue(a.IsNeutral);
            Assert.IsFalse(a.IsFloor);
            Assert.IsFalse(a.IsCeiling);
            Assert.AreEqual(NpcAffinity.Neutral, a);
        }

        [Test]
        public void Ctor_AcceptsBoundaryValues()
        {
            Assert.AreEqual(-100, new NpcAffinity(-100).Value);
            Assert.AreEqual( 100, new NpcAffinity( 100).Value);
            Assert.IsTrue(new NpcAffinity(-100).IsFloor);
            Assert.IsTrue(new NpcAffinity( 100).IsCeiling);
        }

        [Test]
        public void Ctor_RejectsOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcAffinity(-101));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcAffinity( 101));
        }

        [Test]
        public void Clamped_NeverThrows_AndClampsBothEnds()
        {
            Assert.AreEqual(-100, NpcAffinity.Clamped(-999).Value);
            Assert.AreEqual( 100, NpcAffinity.Clamped( 999).Value);
            Assert.AreEqual(  42, NpcAffinity.Clamped(  42).Value);
        }

        // ----- Deltas (spec: +1 / -10 / -50) -----

        [Test]
        public void AddTradeGain_AddsExactlyOne()
        {
            Assert.AreEqual( 1, new NpcAffinity( 0).AddTradeGain().Value);
            Assert.AreEqual(-9, new NpcAffinity(-10).AddTradeGain().Value);
        }

        [Test]
        public void AddTradeGain_ClampsAtCeiling()
        {
            Assert.AreEqual(100, new NpcAffinity(100).AddTradeGain().Value, "ceiling must clamp, not throw");
        }

        [Test]
        public void AddAttackPenalty_SubtractsExactlyTen()
        {
            Assert.AreEqual( -10, new NpcAffinity(  0).AddAttackPenalty().Value);
            Assert.AreEqual(  50, new NpcAffinity( 60).AddAttackPenalty().Value);
        }

        [Test]
        public void AddAttackPenalty_ClampsAtFloor()
        {
            Assert.AreEqual(-100, new NpcAffinity(-95).AddAttackPenalty().Value);
            Assert.AreEqual(-100, new NpcAffinity(-100).AddAttackPenalty().Value);
        }

        [Test]
        public void AddKillPenalty_SubtractsExactlyFifty()
        {
            Assert.AreEqual( -50, new NpcAffinity(  0).AddKillPenalty().Value);
            Assert.AreEqual(  50, new NpcAffinity(100).AddKillPenalty().Value);
        }

        [Test]
        public void AddKillPenalty_ClampsAtFloor()
        {
            Assert.AreEqual(-100, new NpcAffinity(-60).AddKillPenalty().Value);
            Assert.AreEqual(-100, new NpcAffinity(-100).AddKillPenalty().Value);
        }

        [Test]
        public void Asymmetry_TradeGainLessThanAttackPenalty()
        {
            // Spec rule: "Affinity increase < Affinity decrease".
            int tradeGain     = new NpcAffinity(0).AddTradeGain().Value         - 0;
            int attackPenalty = 0 - new NpcAffinity(0).AddAttackPenalty().Value;
            int killPenalty   = 0 - new NpcAffinity(0).AddKillPenalty().Value;
            Assert.Less(tradeGain, attackPenalty, "trade gain must be smaller than attack penalty");
            Assert.Less(tradeGain, killPenalty,   "trade gain must be smaller than kill penalty");
            Assert.Less(attackPenalty, killPenalty, "attack penalty must be smaller than kill penalty");
        }

        // ----- Price formula (spec examples) -----

        [Test]
        public void PriceMultiplierPercent_MatchesSpecExamples()
        {
            Assert.AreEqual(300, new NpcAffinity(-100).PriceMultiplierPercent, "spec: -100 → ×3.0");
            Assert.AreEqual(200, new NpcAffinity(   0).PriceMultiplierPercent, "spec:    0 → ×2.0");
            Assert.AreEqual(100, new NpcAffinity( 100).PriceMultiplierPercent, "spec:  100 → ×1.0");
        }

        [Test]
        public void PriceMultiplierPercent_IsLinearInAffinity()
        {
            for (int v = -100; v <= 100; v++)
                Assert.AreEqual(200 - v, new NpcAffinity(v).PriceMultiplierPercent);
        }

        // ----- Equality / hash -----

        [Test]
        public void Equality_ByValue()
        {
            Assert.AreEqual(new NpcAffinity(42), new NpcAffinity(42));
            Assert.AreEqual(new NpcAffinity(42).GetHashCode(), new NpcAffinity(42).GetHashCode());
            Assert.AreNotEqual(new NpcAffinity(42), new NpcAffinity(43));
        }
    }
}
