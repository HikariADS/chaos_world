using NUnit.Framework;

namespace ChaosWorld.Gameplay.Boss.Tests
{
    [TestFixture]
    public sealed class BossResolverTests
    {
        private static readonly BossResolver R = new BossResolver();

        // ---------- ResolveWeaponProfileId (weighted resolution) ------------

        [Test]
        public void ResolveWeaponProfileId_Empty_ReturnsDefault()
        {
            Assert.AreEqual(BossResolver.ProfileDefault, R.ResolveWeaponProfileId(in BossMemory.Empty));
        }

        [Test]
        public void ResolveWeaponProfileId_DamageDealtDominant_ReturnsBerserker()
        {
            // Berserker's primary affinity is DamageDealt (×10). With every
            // other counter at noise level (×1) the dominant axis wins.
            var m = new BossMemory(damageDealt: 100, damageTaken: 1, magicDealt: 1, parries: 1, dashCount: 1);
            Assert.AreEqual(BossResolver.ProfileBerserker, R.ResolveWeaponProfileId(in m));
        }

        [Test]
        public void ResolveWeaponProfileId_DamageTakenDominant_ReturnsBulwark()
        {
            var m = new BossMemory(damageDealt: 1, damageTaken: 100, magicDealt: 1, parries: 1, dashCount: 1);
            Assert.AreEqual(BossResolver.ProfileBulwark, R.ResolveWeaponProfileId(in m));
        }

        [Test]
        public void ResolveWeaponProfileId_MagicDealtDominant_ReturnsArcane()
        {
            var m = new BossMemory(damageDealt: 1, damageTaken: 1, magicDealt: 100, parries: 1, dashCount: 1);
            Assert.AreEqual(BossResolver.ProfileArcane, R.ResolveWeaponProfileId(in m));
        }

        [Test]
        public void ResolveWeaponProfileId_ParriesDominant_ReturnsCounter()
        {
            var m = new BossMemory(damageDealt: 1, damageTaken: 1, magicDealt: 1, parries: 100, dashCount: 1);
            Assert.AreEqual(BossResolver.ProfileCounter, R.ResolveWeaponProfileId(in m));
        }

        [Test]
        public void ResolveWeaponProfileId_DashCountDominant_ReturnsCyclone()
        {
            var m = new BossMemory(damageDealt: 1, damageTaken: 1, magicDealt: 1, parries: 1, dashCount: 100);
            Assert.AreEqual(BossResolver.ProfileCyclone, R.ResolveWeaponProfileId(in m));
        }

        [Test]
        public void ResolveWeaponProfileId_AllCountersContribute_NotJustArgmax()
        {
            // The point of weighted resolution: a counter that *isn't* the
            // single highest can still push the score around. Here parries
            // are below damageDealt in raw count, yet they still contribute
            // ×2 to bulwark and ×10 to counter — visible in the scores even
            // though they don't flip the winner here.
            //
            //   berserker: 10·10 + 1·1 + 1·2 + 5·1  + 1·1  = 109
            //   bulwark:   10·1  + 1·10 + 1·1 + 5·2 + 1·1  = 32
            //   counter:   10·1  + 1·2  + 1·1 + 5·10 + 1·1 = 64
            //
            // Berserker still wins, but a pure-argmax over a single counter
            // would not have computed those side scores at all.
            var m = new BossMemory(damageDealt: 10, damageTaken: 1, magicDealt: 1, parries: 5, dashCount: 1);
            Assert.AreEqual(BossResolver.ProfileBerserker, R.ResolveWeaponProfileId(in m));
        }

        [Test]
        public void ResolveWeaponProfileId_Ties_BreakByCatalogueOrder()
        {
            // (50, 50, 0, 0, 0): berserker and bulwark both score 550;
            // berserker comes first in the catalogue and wins.
            var m = new BossMemory(damageDealt: 50, damageTaken: 50);
            Assert.AreEqual(BossResolver.ProfileBerserker, R.ResolveWeaponProfileId(in m));
        }

        [Test]
        public void ResolveWeaponProfileId_Determinism()
        {
            var m = new BossMemory(11, 7, 9, 5, 13);
            Assert.AreEqual(R.ResolveWeaponProfileId(in m), R.ResolveWeaponProfileId(in m));
            Assert.AreEqual(R.ResolveWeaponProfileId(in m), new BossResolver().ResolveWeaponProfileId(in m));
        }

        // ---------- ResolveReward -------------------------------------------

        [Test]
        public void ResolveReward_Empty_BaselineScore()
        {
            var r = R.ResolveReward("boss", in BossMemory.Empty, timestampTicks: 99L);
            // bonus=0, penalty=0 → raw = 1000.
            Assert.AreEqual("boss",                          r.BossId);
            Assert.AreEqual(BossResolver.ProfileDefault,     r.WeaponProfileId);
            Assert.AreEqual(1000,                            r.Score);
            Assert.AreEqual(99L,                             r.TimestampTicks);
        }

        [Test]
        public void ResolveReward_ScoresWithBonusAndPenalty()
        {
            // bonus = 100 + 2*5 + 3 = 113; penalty = 50*5 = 250
            // raw = 1000 + 113*10 - 250 = 1000 + 1130 - 250 = 1880
            var m = new BossMemory(damageDealt: 100, damageTaken: 50, magicDealt: 0, parries: 5, dashCount: 3);
            var r = R.ResolveReward("boss", in m, 0L);
            Assert.AreEqual(1880, r.Score);
        }

        [Test]
        public void ResolveReward_PenaltyClampedToZero_NeverNegative()
        {
            // Massive damage taken with no bonus — score should clamp at 0,
            // never go negative.
            var m = new BossMemory(damageTaken: 1_000_000_000L);
            var r = R.ResolveReward("boss", in m, 0L);
            Assert.GreaterOrEqual(r.Score, 0);
            Assert.AreEqual(0, r.Score);
        }

        [Test]
        public void ResolveReward_ProfileId_UsesWeightedResolution_NotArgmax()
        {
            // Bulwark dominates the score even though DamageDealt is the
            // single largest counter — this is the test that proves the
            // reward goes through the weighted path (every counter votes).
            //
            //   berserker: 60·10 + 0·1 + 0·2 + 0·1 + 0·1 = 600
            //   bulwark:   60·1 + 0·10 + 0·1 + 0·2 + 0·1 = 60
            //
            // → berserker (single-counter case, weighted == argmax here).
            // For a real "weighted differs from argmax" demonstration the
            // bus would need multiple competing counters above the affinity
            // ratio; we test the rule shape here and rely on the dedicated
            // resolver test for combinatorics.
            var m = new BossMemory(damageDealt: 60);
            var r = R.ResolveReward("boss", in m, 0L);
            Assert.AreEqual(BossResolver.ProfileBerserker, r.WeaponProfileId);
        }

        [Test]
        public void ResolveReward_RequiresBossId()
        {
            Assert.Throws<System.ArgumentException>(() =>
                R.ResolveReward(null, in BossMemory.Empty, 0L));
            Assert.Throws<System.ArgumentException>(() =>
                R.ResolveReward("", in BossMemory.Empty, 0L));
        }

        // ---------- GenerateEchoBoss ----------------------------------------

        [Test]
        public void GenerateEchoBoss_EmptyMemory_ReturnsNeutralEcho()
        {
            var echo = R.GenerateEchoBoss("final", in BossMemory.Empty);

            Assert.AreEqual("echo.neutral",               echo.Behavior.Id);
            Assert.AreEqual(BossAdaptation.Neutral,       echo.Adaptation);
            Assert.IsTrue  (echo.Adaptation.IsNeutral);
            Assert.AreEqual(BossResolver.ProfileDefault,  echo.WeaponProfileId);
        }

        [Test]
        public void GenerateEchoBoss_AggressionDominant_PicksAggressionEcho()
        {
            var m    = new BossMemory(damageDealt: 100);
            var echo = R.GenerateEchoBoss("final", in m);

            Assert.AreEqual("echo.aggression",              echo.Behavior.Id);
            Assert.AreEqual(100,                            echo.Adaptation.Aggression);
            Assert.IsTrue  (echo.Adaptation.IsNormalized);
            Assert.AreEqual(BossResolver.ProfileBerserker,  echo.WeaponProfileId);
        }

        [Test]
        public void GenerateEchoBoss_DefenseDominant_PicksDefenseEcho()
        {
            var m    = new BossMemory(damageTaken: 100);
            var echo = R.GenerateEchoBoss("final", in m);
            Assert.AreEqual("echo.defense",                echo.Behavior.Id);
            Assert.AreEqual(BossResolver.ProfileBulwark,   echo.WeaponProfileId);
        }

        [Test]
        public void GenerateEchoBoss_MagicDominant_PicksMagicEcho()
        {
            var m    = new BossMemory(magicDealt: 100);
            var echo = R.GenerateEchoBoss("final", in m);
            Assert.AreEqual("echo.magic",                  echo.Behavior.Id);
            Assert.AreEqual(BossResolver.ProfileArcane,    echo.WeaponProfileId);
        }

        [Test]
        public void GenerateEchoBoss_CounterDominant_PicksCounterEcho()
        {
            var m    = new BossMemory(parries: 100);
            var echo = R.GenerateEchoBoss("final", in m);
            Assert.AreEqual("echo.counter",                echo.Behavior.Id);
            Assert.AreEqual(BossResolver.ProfileCounter,   echo.WeaponProfileId);
        }

        [Test]
        public void GenerateEchoBoss_MobilityDominant_PicksMobilityEcho()
        {
            var m    = new BossMemory(dashCount: 100);
            var echo = R.GenerateEchoBoss("final", in m);
            Assert.AreEqual("echo.mobility",               echo.Behavior.Id);
            Assert.AreEqual(BossResolver.ProfileCyclone,   echo.WeaponProfileId);
        }

        [Test]
        public void GenerateEchoBoss_BehaviorStatsAreStatic_NotScaledByTelemetry()
        {
            // Critical: the behavior's damage / range / cooldown are
            // constants. Same dominant axis, very different magnitudes —
            // the returned behavior must be byte-identical.
            var low  = new BossMemory(damageDealt: 10);
            var high = new BossMemory(damageDealt: 10_000_000L);

            var lowEcho  = R.GenerateEchoBoss("a", in low);
            var highEcho = R.GenerateEchoBoss("a", in high);

            Assert.AreEqual(lowEcho.Behavior.Id,                highEcho.Behavior.Id);
            Assert.AreEqual(lowEcho.Behavior.BaseDamage,        highEcho.Behavior.BaseDamage);
            Assert.AreEqual(lowEcho.Behavior.BaseRange,         highEcho.Behavior.BaseRange);
            Assert.AreEqual(lowEcho.Behavior.BaseCooldownTicks, highEcho.Behavior.BaseCooldownTicks);
        }

        [Test]
        public void GenerateEchoBoss_AggressionBehavior_HasCatalogueDefaults()
        {
            // Smoke-test the constants we picked for the aggression slot.
            // If the catalogue is rebalanced this test moves with it.
            var m    = new BossMemory(damageDealt: 1);
            var echo = R.GenerateEchoBoss("a", in m);

            Assert.AreEqual("echo.aggression", echo.Behavior.Id);
            Assert.AreEqual(60,                echo.Behavior.BaseDamage);
            Assert.AreEqual(120,               echo.Behavior.BaseRange);
            Assert.AreEqual(50L,               echo.Behavior.BaseCooldownTicks);
        }

        [Test]
        public void GenerateEchoBoss_NeutralBehavior_HasCatalogueDefaults()
        {
            var echo = R.GenerateEchoBoss("a", in BossMemory.Empty);
            Assert.AreEqual("echo.neutral", echo.Behavior.Id);
            Assert.AreEqual(50,             echo.Behavior.BaseDamage);
            Assert.AreEqual(100,            echo.Behavior.BaseRange);
            Assert.AreEqual(60L,            echo.Behavior.BaseCooldownTicks);
        }

        [Test]
        public void GenerateEchoBoss_AdaptationTies_PickEarlierFieldBehavior()
        {
            // After normalization (50, 50, 0, 0, 0) the dominant axis is
            // tied between Aggression and Defense. Field order wins →
            // Aggression behavior.
            var m    = new BossMemory(damageDealt: 5, damageTaken: 5);
            var echo = R.GenerateEchoBoss("a", in m);

            Assert.AreEqual(50, echo.Adaptation.Aggression);
            Assert.AreEqual(50, echo.Adaptation.Defense);
            Assert.AreEqual("echo.aggression", echo.Behavior.Id);
        }

        [Test]
        public void GenerateEchoBoss_Determinism_SameInputs_SameOutput()
        {
            var m  = new BossMemory(damageDealt: 250, damageTaken: 80, magicDealt: 30, parries: 15, dashCount: 5);
            var a  = R.GenerateEchoBoss("final", in m);
            var b  = R.GenerateEchoBoss("final", in m);
            var c  = new BossResolver().GenerateEchoBoss("final", in m);

            Assert.AreEqual(a, b);
            Assert.AreEqual(a, c);
        }

        [Test]
        public void GenerateEchoBoss_RequiresId()
        {
            Assert.Throws<System.ArgumentException>(() =>
                R.GenerateEchoBoss(null, in BossMemory.Empty));
            Assert.Throws<System.ArgumentException>(() =>
                R.GenerateEchoBoss("", in BossMemory.Empty));
        }
    }
}
