using System;
using System.Collections.Generic;
using ChaosWorld.Data.Runtime;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Boss.Tests
{
    [TestFixture]
    public sealed class BossDefinitionTests
    {
        // ---------- BossPhase ------------------------------------------------

        [Test]
        public void BossPhase_Ctor_RejectsInvalidArgs()
        {
            Assert.Throws<ArgumentException>          (() => new BossPhase(null, 50, 100, 100, "B"));
            Assert.Throws<ArgumentException>          (() => new BossPhase("",   50, 100, 100, "B"));
            Assert.Throws<ArgumentException>          (() => new BossPhase("P",  50, 100, 100, null));
            Assert.Throws<ArgumentException>          (() => new BossPhase("P",  50, 100, 100, ""));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhase("P", -1, 100, 100, "B"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhase("P", 101, 100, 100, "B"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhase("P",  50,  -1, 100, "B"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhase("P",  50, 100,  -1, "B"));
        }

        // ---------- BossBehavior ---------------------------------------------

        [Test]
        public void BossBehavior_Ctor_RequiresAtLeastOnePattern()
        {
            Assert.Throws<ArgumentException>(() =>
                new BossBehavior("B", new string[0], 10, 100, 60L));
        }

        [Test]
        public void BossBehavior_Patterns_AreDefensivelyCopied()
        {
            var list = new List<string> { "a", "b" };
            var b    = new BossBehavior("B", list, 10, 100, 60L);
            list[0]  = "MUTATED";
            Assert.AreEqual("a", b.Patterns[0], "behavior must not alias caller's list");
        }

        [Test]
        public void BossBehavior_Ctor_RejectsNegativeBaseStats()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossBehavior("B", new[] { "a" }, -1, 100,  60L));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossBehavior("B", new[] { "a" }, 10,  -1,  60L));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossBehavior("B", new[] { "a" }, 10, 100, -1L));
        }

        // ---------- BossDefinition -------------------------------------------

        [Test]
        public void BossDefinition_Build_StoresFieldsAndDescendingPhases()
        {
            var def = Defs.ThreePhaseBoss("scripted");

            Assert.AreEqual("scripted",  def.Id);
            Assert.AreEqual(1000,        def.BaseMaxHealth);
            Assert.AreEqual(3,           def.Phases.Count);
            Assert.AreEqual(3,           def.Behaviors.Count);

            // Phases are strictly descending in HealthThresholdPercent.
            Assert.AreEqual(100, def.Phases[0].HealthThresholdPercent);
            Assert.AreEqual( 60, def.Phases[1].HealthThresholdPercent);
            Assert.AreEqual( 25, def.Phases[2].HealthThresholdPercent);
        }

        [Test]
        public void BossDefinition_RejectsAscendingPhases()
        {
            var behaviors = new List<BossBehavior>
            {
                new BossBehavior("B", new[] { "a" }, 10, 100, 60L),
            };
            var phases = new List<BossPhase>
            {
                new BossPhase("P1", 50, 100, 100, "B"),
                new BossPhase("P2", 75, 100, 100, "B"),  // ascending — not allowed
            };
            Assert.Throws<ArgumentException>(() =>
                new BossDefinition("boss", "boss", 1000, phases, behaviors));
        }

        [Test]
        public void BossDefinition_RejectsOrphanBehaviorReference()
        {
            var behaviors = new List<BossBehavior>
            {
                new BossBehavior("B1", new[] { "a" }, 10, 100, 60L),
            };
            var phases = new List<BossPhase>
            {
                new BossPhase("P1", 100, 100, 100, "B1"),
                new BossPhase("P2",  50, 100, 100, "ghost"),
            };
            Assert.Throws<ArgumentException>(() =>
                new BossDefinition("boss", "boss", 1000, phases, behaviors));
        }

        [Test]
        public void BossDefinition_RejectsDuplicateBehaviorIds()
        {
            var behaviors = new List<BossBehavior>
            {
                new BossBehavior("B1", new[] { "a" }, 10, 100, 60L),
                new BossBehavior("B1", new[] { "b" }, 10, 100, 60L),
            };
            var phases = new List<BossPhase>
            {
                new BossPhase("P1", 100, 100, 100, "B1"),
            };
            Assert.Throws<ArgumentException>(() =>
                new BossDefinition("boss", "boss", 1000, phases, behaviors));
        }

        [Test]
        public void BossDefinition_GetBehavior_ThrowsOnUnknownId()
        {
            var def = Defs.ThreePhaseBoss();
            Assert.Throws<KeyNotFoundException>(() => def.GetBehavior("ghost"));
        }

        [Test]
        public void BossDefinition_RejectsZeroOrNegativeMaxHealth()
        {
            var behaviors = new List<BossBehavior>
            {
                new BossBehavior("B", new[] { "a" }, 10, 100, 60L),
            };
            var phases = new List<BossPhase>
            {
                new BossPhase("P", 100, 100, 100, "B"),
            };
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BossDefinition("boss", "boss",    0, phases, behaviors));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new BossDefinition("boss", "boss",  -10, phases, behaviors));
        }

        // ---------- BossMemory + adapter -------------------------------------

        [Test]
        public void BossMemory_Empty_IsZeroEverywhere()
        {
            var m = BossMemory.Empty;
            Assert.IsTrue(m.IsEmpty);
            Assert.AreEqual(0L, m.Total);
        }

        [Test]
        public void BossMemory_FromState_PreservesFields()
        {
            var state = new TelemetryState(
                damageDealt: 11,
                damageTaken: 22,
                magicDealt:  33,
                parries:     44,
                dashCount:   55);

            var m = BossMemory.FromState(state);

            Assert.AreEqual(11L, m.DamageDealt);
            Assert.AreEqual(22L, m.DamageTaken);
            Assert.AreEqual(33L, m.MagicDealt);
            Assert.AreEqual(44L, m.Parries);
            Assert.AreEqual(55L, m.DashCount);
            Assert.AreEqual(11L + 22L + 33L + 44L + 55L, m.Total);
            Assert.IsFalse(m.IsEmpty);
        }

        [Test]
        public void BossMemory_RejectsNegativeValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossMemory(damageDealt: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossMemory(damageTaken: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossMemory(magicDealt:  -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossMemory(parries:     -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossMemory(dashCount:   -1));
        }

        // ---------- BossAdaptation -------------------------------------------

        [Test]
        public void BossAdaptation_Neutral_IsAllZeros()
        {
            var n = BossAdaptation.Neutral;
            Assert.AreEqual(0, n.Aggression);
            Assert.AreEqual(0, n.Defense);
            Assert.AreEqual(0, n.Magic);
            Assert.AreEqual(0, n.Counter);
            Assert.AreEqual(0, n.Mobility);
            Assert.IsTrue (n.IsNeutral);
            Assert.IsFalse(n.IsNormalized);
        }

        [Test]
        public void BossAdaptation_Normalized_SumsToHundred()
        {
            var a = new BossAdaptation(40, 30, 20, 10, 0);
            Assert.AreEqual(100, a.Total);
            Assert.IsTrue (a.IsNormalized);
            Assert.IsFalse(a.IsNeutral);
        }

        [Test]
        public void BossAdaptation_RejectsNegativeValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossAdaptation(-1, 0, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossAdaptation(0, -1, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossAdaptation(0, 0, -1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossAdaptation(0, 0, 0, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossAdaptation(0, 0, 0, 0, -1));
        }

        [Test]
        public void BossAdaptation_RejectsInvalidSum()
        {
            // Sum must be 0 (Neutral) or exactly 100 (normalized).
            Assert.Throws<ArgumentException>(() => new BossAdaptation(50, 50, 50, 0, 0)); // 150
            Assert.Throws<ArgumentException>(() => new BossAdaptation(30, 30, 30, 0, 0)); // 90
            Assert.Throws<ArgumentException>(() => new BossAdaptation(1,  0,  0,  0, 0)); // 1
        }

        [Test]
        public void BossAdaptation_Equality_FieldwiseDeep()
        {
            var a = new BossAdaptation(40, 30, 20, 10, 0);
            var b = new BossAdaptation(40, 30, 20, 10, 0);
            var c = new BossAdaptation(30, 30, 20, 10, 10);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.AreNotEqual(a, c);
        }

        // ---------- BossMemory.Normalize -------------------------------------

        [Test]
        public void Normalize_EmptyMemory_ReturnsNeutral()
        {
            Assert.AreEqual(BossAdaptation.Neutral, BossMemory.Empty.Normalize());
        }

        [Test]
        public void Normalize_SingleCounter_GivesHundredToThatAxis()
        {
            Assert.AreEqual(new BossAdaptation(100, 0, 0, 0, 0),
                            new BossMemory(damageDealt: 7).Normalize());
            Assert.AreEqual(new BossAdaptation(0, 100, 0, 0, 0),
                            new BossMemory(damageTaken: 7).Normalize());
            Assert.AreEqual(new BossAdaptation(0, 0, 100, 0, 0),
                            new BossMemory(magicDealt:  7).Normalize());
            Assert.AreEqual(new BossAdaptation(0, 0, 0, 100, 0),
                            new BossMemory(parries:     7).Normalize());
            Assert.AreEqual(new BossAdaptation(0, 0, 0, 0, 100),
                            new BossMemory(dashCount:   7).Normalize());
        }

        [Test]
        public void Normalize_EvenSplit_ProducesEvenShares()
        {
            // total=5, each share = 20 exactly, residual=0.
            var a = new BossMemory(1, 1, 1, 1, 1).Normalize();
            Assert.AreEqual(new BossAdaptation(20, 20, 20, 20, 20), a);
        }

        [Test]
        public void Normalize_TwoCounters_ProportionalShares()
        {
            // total=4, raw=(3,1): 3·100/4=75, 1·100/4=25; sum=100 exact.
            var a = new BossMemory(damageDealt: 3, damageTaken: 1).Normalize();
            Assert.AreEqual(new BossAdaptation(75, 25, 0, 0, 0), a);
            Assert.IsTrue(a.IsNormalized);
        }

        [Test]
        public void Normalize_AlwaysSumsToHundred_ForNonEmptyMemory()
        {
            // Truncation cases — these are exactly where Largest-Remainder
            // matters. Verify the post-redistribution sum is always 100.
            var cases = new[]
            {
                new BossMemory(damageDealt: 2, damageTaken: 1),                                     // total=3
                new BossMemory(damageDealt: 3, damageTaken: 1, magicDealt: 1, parries: 1, dashCount: 1), // total=7
                new BossMemory(damageDealt: 1, damageTaken: 1, magicDealt: 1),                      // total=3
                new BossMemory(damageDealt: 11, damageTaken: 7, magicDealt: 9, parries: 5, dashCount: 13),
            };
            foreach (var m in cases)
            {
                var a = m.Normalize();
                Assert.AreEqual(100, a.Total, "memory " + m + " must normalize to sum=100");
            }
        }

        [Test]
        public void Normalize_Residual_GoesToLargestRemainder_TiesByFieldOrder()
        {
            // total=3 with (1,1,1,0,0): floor = 33 each, sum=99, residual=1.
            // All three remainders are equal (1 each); field order picks
            // the first axis (Aggression).
            var a = new BossMemory(damageDealt: 1, damageTaken: 1, magicDealt: 1).Normalize();
            Assert.AreEqual(new BossAdaptation(34, 33, 33, 0, 0), a);
            Assert.IsTrue(a.IsNormalized);
        }

        [Test]
        public void Normalize_Residual_PrefersLargestFractionalRemainder()
        {
            // total=7 with (3,1,1,1,1):
            //   floor =  42 14 14 14 14   sum=98   residual=2
            //   rem   =   6  2  2  2  2
            // First point → Aggression (rem=6) → 43.
            // Second point → Defense (next highest rem, tied with the
            // remaining three at 2; Defense wins by field order) → 15.
            var a = new BossMemory(damageDealt: 3, damageTaken: 1, magicDealt: 1, parries: 1, dashCount: 1).Normalize();
            Assert.AreEqual(new BossAdaptation(43, 15, 14, 14, 14), a);
        }

        [Test]
        public void Normalize_Determinism_CrossInstance()
        {
            var m = new BossMemory(11, 7, 9, 5, 13);
            Assert.AreEqual(m.Normalize(), m.Normalize());
        }
    }
}
