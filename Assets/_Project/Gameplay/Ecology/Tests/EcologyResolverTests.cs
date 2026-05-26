using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Ecology.Tests
{
    [TestFixture]
    public sealed class EcologyResolverTests
    {
        private static readonly EcologyResolver R = new EcologyResolver();
        private static readonly EcologyProfile  P = EcologyProfile.Default();

        // ---------- Argument validation ----------

        [Test]
        public void Resolve_NullProfile_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                R.Resolve(null, EcologyKind.MonsterKilled, 5L));
        }

        [Test]
        public void Resolve_NegativeCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                R.Resolve(P, EcologyKind.MonsterKilled, -1L));
        }

        // ---------- MonsterKilled: "fewer spawns / stronger" ----------

        [Test]
        public void Resolve_MonsterKilled_BelowFirstThreshold_IsNeutral()
        {
            // Default first monster threshold is 10. At 5 → no rules fire.
            var m = R.Resolve(P, EcologyKind.MonsterKilled, 5L);
            Assert.AreEqual(EcologyModifier.Neutral, m);
        }

        [Test]
        public void Resolve_MonsterKilled_AtFirstThreshold_AppliesTierOne()
        {
            // 10 kills → -10 spawn, +5 strength on top of Neutral.
            var m = R.Resolve(P, EcologyKind.MonsterKilled, 10L);
            Assert.AreEqual( 90, m.SpawnRatePercent);
            Assert.AreEqual(105, m.StrengthPercent);
            Assert.AreEqual(100, m.DensityPercent);
            Assert.AreEqual(100, m.NpcAppearancePercent);
            Assert.AreEqual(100, m.StructureChancePercent);
        }

        [Test]
        public void Resolve_MonsterKilled_CrossingTwoTiers_StacksAdditively()
        {
            // 50 kills → tiers 1 & 2 fire (-10+-20 spawn, +5+10 strength).
            var m = R.Resolve(P, EcologyKind.MonsterKilled, 50L);
            Assert.AreEqual( 70, m.SpawnRatePercent);
            Assert.AreEqual(115, m.StrengthPercent);
        }

        [Test]
        public void Resolve_MonsterKilled_AllTiers_ProducesFinalShape()
        {
            // 200 kills → all 3 tiers (-60 spawn cumulative, +35 strength).
            var m = R.Resolve(P, EcologyKind.MonsterKilled, 200L);
            Assert.AreEqual( 40, m.SpawnRatePercent);
            Assert.AreEqual(135, m.StrengthPercent);
        }

        [Test]
        public void Resolve_MonsterKilled_RunawayCount_DoesNotAddBeyondAuthored()
        {
            // 10_000 still has only 3 authored tiers — same as 200.
            var max  = R.Resolve(P, EcologyKind.MonsterKilled, 10_000L);
            var auth = R.Resolve(P, EcologyKind.MonsterKilled, 200L);
            Assert.AreEqual(auth, max);
        }

        // ---------- ResourceMined: "lower density" ----------

        [Test]
        public void Resolve_ResourceMined_AllTiers_LowersDensity()
        {
            // 500 mined → density -10 + -20 + -30 = -60 from 100 → 40.
            var m = R.Resolve(P, EcologyKind.ResourceMined, 500L);
            Assert.AreEqual(40,  m.DensityPercent);
            Assert.AreEqual(100, m.SpawnRatePercent, "monster rules don't fire on ore counts");
        }

        // ---------- NpcKilled: "lower npc appearance", can floor at 0 ----------

        [Test]
        public void Resolve_NpcKilled_RunawayCount_FloorsAtZero()
        {
            // All 3 tiers → npc -20 + -40 + -60 = -120 from 100 → -20 raw,
            // clamped to 0 by ClampedToDefaultBounds (npc floor is 0).
            var m = R.Resolve(P, EcologyKind.NpcKilled, 1000L);
            Assert.AreEqual(0, m.NpcAppearancePercent);
        }

        // ---------- BlocksPlaced: "more structures" ----------

        [Test]
        public void Resolve_BlocksPlaced_AllTiers_RaisesStructureChance()
        {
            // 2000+ → +10 + +25 + +50 = +85 from 100 → 185 (under 300 ceiling).
            var m = R.Resolve(P, EcologyKind.BlocksPlaced, 3000L);
            Assert.AreEqual(185, m.StructureChancePercent);
        }

        // ---------- Spawn-rate floor: extreme delta + clamping ----------

        [Test]
        public void Resolve_SpawnRate_NeverDropsBelowFloor()
        {
            // Build a profile whose effect would drive SpawnRate to -100;
            // resolver clamps to the modifier's 10 floor.
            var hammer = new EcologyProfile("hammer", new[]
            {
                new EcologyRule(EcologyKind.MonsterKilled, 1L,
                    new EcologyModifier(-200, 0, 0, 0, 0)),
            });
            var m = R.Resolve(hammer, EcologyKind.MonsterKilled, 5L);
            Assert.AreEqual(10, m.SpawnRatePercent, "floor is 10, not 0 or negative");
        }

        // ---------- Cross-kind isolation ----------

        [Test]
        public void Resolve_OnlyAppliesRulesForRequestedKind()
        {
            // Even if the monster ruleset is rich, asking about a kind
            // with no rules leaves Neutral.
            var profile = new EcologyProfile("monster-only", new[]
            {
                new EcologyRule(EcologyKind.MonsterKilled, 1L, new EcologyModifier(-50, 100, -50, 50, 50)),
            });
            var m = R.Resolve(profile, EcologyKind.ResourceMined, 10000L);
            Assert.AreEqual(EcologyModifier.Neutral, m);
        }

        // ---------- Determinism ----------

        [Test]
        public void Resolve_Determinism()
        {
            var a = R.Resolve(P, EcologyKind.MonsterKilled, 73L);
            var b = R.Resolve(P, EcologyKind.MonsterKilled, 73L);
            var c = new EcologyResolver().Resolve(P, EcologyKind.MonsterKilled, 73L);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a, c);
        }
    }
}
