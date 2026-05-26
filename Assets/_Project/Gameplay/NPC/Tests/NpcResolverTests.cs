using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    public class NpcResolverTests
    {
        private NpcResolver _resolver;

        [SetUp]
        public void Setup() => _resolver = new NpcResolver();

        // ----- Buy price (spec formula) -----

        [Test]
        public void Buy_MatchesSpecExamples()
        {
            // spec: priceMultiplier = (200 - affinity) / 100
            //  -100 → ×3.0,  0 → ×2.0,  100 → ×1.0
            Assert.AreEqual(300, _resolver.PriceForVisitorBuys(100, new NpcAffinity(-100)));
            Assert.AreEqual(200, _resolver.PriceForVisitorBuys(100, new NpcAffinity(   0)));
            Assert.AreEqual(100, _resolver.PriceForVisitorBuys(100, new NpcAffinity( 100)));
        }

        [Test]
        public void Buy_ScalesWithBasePrice()
        {
            Assert.AreEqual(50,  _resolver.PriceForVisitorBuys(25, new NpcAffinity(0)));
            Assert.AreEqual(75,  _resolver.PriceForVisitorBuys(25, new NpcAffinity(-100)));
            Assert.AreEqual(25,  _resolver.PriceForVisitorBuys(25, new NpcAffinity( 100)));
        }

        [Test]
        public void Buy_BaseZero_AlwaysZero()
        {
            Assert.AreEqual(0, _resolver.PriceForVisitorBuys(0, new NpcAffinity(-100)));
            Assert.AreEqual(0, _resolver.PriceForVisitorBuys(0, new NpcAffinity( 100)));
        }

        [Test]
        public void Buy_RejectsNegativeBase()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _resolver.PriceForVisitorBuys(-1, NpcAffinity.Neutral));
        }

        // ----- Sell price (natural inverse) -----

        [Test]
        public void Sell_MatchesInverseOfBuy()
        {
            //   basePrice × 100 / (200 - affinity)
            //   affinity =  100 → mult 100  → base
            //   affinity =    0 → mult 200  → base / 2
            //   affinity = -100 → mult 300  → base / 3
            Assert.AreEqual(100, _resolver.PriceForVisitorSells(100, new NpcAffinity( 100)));
            Assert.AreEqual( 50, _resolver.PriceForVisitorSells(100, new NpcAffinity(   0)));
            Assert.AreEqual( 33, _resolver.PriceForVisitorSells(100, new NpcAffinity(-100)));
        }

        [Test]
        public void Sell_FavoursHighAffinity()
        {
            // monotonic non-decreasing in affinity for non-zero base.
            int prev = int.MinValue;
            for (int aff = -100; aff <= 100; aff++)
            {
                int v = _resolver.PriceForVisitorSells(60, new NpcAffinity(aff));
                Assert.LessOrEqual(prev, v, "sell payout must not decrease as affinity increases (was " + prev + " → " + v + " at " + aff + ")");
                prev = v;
            }
        }

        [Test]
        public void Sell_RejectsNegativeBase()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _resolver.PriceForVisitorSells(-1, NpcAffinity.Neutral));
        }

        // ----- Offer count -----

        [Test]
        public void OfferCount_LinearInAffinity()
        {
            //  maxCount × (100 + affinity) / 200
            Assert.AreEqual(0,  _resolver.OfferCountFor(10, new NpcAffinity(-100)));
            Assert.AreEqual(5,  _resolver.OfferCountFor(10, new NpcAffinity(   0)));
            Assert.AreEqual(10, _resolver.OfferCountFor(10, new NpcAffinity( 100)));
        }

        [Test]
        public void OfferCount_NeverExceedsMax_AndNeverGoesNegative()
        {
            for (int aff = -100; aff <= 100; aff++)
            {
                int v = _resolver.OfferCountFor(7, new NpcAffinity(aff));
                Assert.GreaterOrEqual(v, 0);
                Assert.LessOrEqual(v, 7);
            }
        }

        // ----- Spawn chance -----

        [Test]
        public void SpawnChance_AffinityScalesBase()
        {
            var rule = new NpcSpawnRule("npc", baseSpawnChancePercent: 60, killsBeforePenalty: 0, penaltyPerKillPercent: 0);
            Assert.AreEqual( 0, _resolver.SpawnChancePercent(in rule, new NpcAffinity(-100), 0));
            Assert.AreEqual(30, _resolver.SpawnChancePercent(in rule, new NpcAffinity(   0), 0));
            Assert.AreEqual(60, _resolver.SpawnChancePercent(in rule, new NpcAffinity( 100), 0));
        }

        [Test]
        public void SpawnChance_EcologyPenaltyKicksInAfterThreshold()
        {
            var rule = new NpcSpawnRule("npc", baseSpawnChancePercent: 60, killsBeforePenalty: 1, penaltyPerKillPercent: 10);
            // affinity 0 → afterAffinity = 30
            Assert.AreEqual(30, _resolver.SpawnChancePercent(in rule, NpcAffinity.Neutral, 0), "below threshold = no penalty");
            Assert.AreEqual(30, _resolver.SpawnChancePercent(in rule, NpcAffinity.Neutral, 1), "exactly at threshold = no penalty");
            Assert.AreEqual(20, _resolver.SpawnChancePercent(in rule, NpcAffinity.Neutral, 2), "one kill over → −10");
            Assert.AreEqual(10, _resolver.SpawnChancePercent(in rule, NpcAffinity.Neutral, 3), "two kills over → −20");
        }

        [Test]
        public void SpawnChance_ClampsAtZeroOnRunaway()
        {
            var rule = new NpcSpawnRule("npc", baseSpawnChancePercent: 60, killsBeforePenalty: 1, penaltyPerKillPercent: 10);
            Assert.AreEqual(0, _resolver.SpawnChancePercent(in rule, NpcAffinity.Neutral, 9999));
        }

        [Test]
        public void SpawnChance_ClampsAt100()
        {
            var rule = new NpcSpawnRule("npc", baseSpawnChancePercent: 100, killsBeforePenalty: 0, penaltyPerKillPercent: 0);
            Assert.AreEqual(100, _resolver.SpawnChancePercent(in rule, new NpcAffinity(100), 0));
        }

        [Test]
        public void SpawnChance_RejectsNegativeKillCount()
        {
            var rule = new NpcSpawnRule("npc", baseSpawnChancePercent: 50, killsBeforePenalty: 0, penaltyPerKillPercent: 0);
            Assert.Throws<ArgumentOutOfRangeException>(() => _resolver.SpawnChancePercent(in rule, NpcAffinity.Neutral, -1));
        }

        [Test]
        public void Determinism_RepeatedCallsAreIdentical()
        {
            var rule = new NpcSpawnRule("npc", baseSpawnChancePercent: 75, killsBeforePenalty: 3, penaltyPerKillPercent: 12);
            for (int i = 0; i < 64; i++)
                Assert.AreEqual(
                    _resolver.SpawnChancePercent(in rule, new NpcAffinity(17), 5),
                    _resolver.SpawnChancePercent(in rule, new NpcAffinity(17), 5));
        }
    }
}
