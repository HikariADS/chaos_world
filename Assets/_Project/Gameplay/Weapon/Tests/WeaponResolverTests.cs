using NUnit.Framework;

namespace ChaosWorld.Gameplay.Weapon.Tests
{
    /// <summary>
    /// Validates <see cref="WeaponResolver"/>'s weighted-normalization
    /// behavior. The catalogue under test is the built-in one (default +
    /// berserker + bulwark + arcane + counter + cyclone). Tests assert on
    /// the resolved <see cref="WeaponEvolutionProfile.Id"/> so they're
    /// independent of the exact stat/mechanic values in the catalogue.
    /// </summary>
    [TestFixture]
    public sealed class WeaponResolverTests
    {
        private static readonly WeaponResolver R = new WeaponResolver();

        // ---------------------------------------------------------------
        // Default profile (zero-total short-circuit)
        // ---------------------------------------------------------------

        [Test]
        public void AllZero_Returns_DefaultProfile()
        {
            var p = R.Resolve(in WeaponTelemetry.Empty);
            Assert.AreEqual("default", p.Id);
            Assert.AreSame(R.DefaultProfile, p, "the default profile instance is returned");
        }

        [Test]
        public void DefaultProfile_IsStatNeutral_NoMechanics()
        {
            var def = R.DefaultProfile;
            Assert.AreEqual(WeaponModifier.Identity, def.Modifier);
            Assert.AreEqual(WeaponMechanics.None,    def.Mechanics);
            Assert.AreEqual(0,                       def.Priority,
                "default carries the lowest priority — never wins a tie against a real profile");
        }

        // ---------------------------------------------------------------
        // Per-metric dominance
        // ---------------------------------------------------------------

        [Test]
        public void DominantDamageDealt_Returns_BerserkerProfile()
        {
            var t = new WeaponTelemetry(damageDealt: 100, damageTaken: 1, magicDealt: 1, parries: 1, dashCount: 1);
            Assert.AreEqual("berserker", R.Resolve(in t).Id);
        }

        [Test]
        public void DominantDamageTaken_Returns_BulwarkProfile()
        {
            var t = new WeaponTelemetry(damageDealt: 1, damageTaken: 100, magicDealt: 1, parries: 1, dashCount: 1);
            Assert.AreEqual("bulwark", R.Resolve(in t).Id);
        }

        [Test]
        public void DominantMagicDealt_Returns_ArcaneProfile()
        {
            var t = new WeaponTelemetry(damageDealt: 1, damageTaken: 1, magicDealt: 100, parries: 1, dashCount: 1);
            Assert.AreEqual("arcane", R.Resolve(in t).Id);
        }

        [Test]
        public void DominantParries_Returns_CounterProfile()
        {
            var t = new WeaponTelemetry(damageDealt: 1, damageTaken: 1, magicDealt: 1, parries: 100, dashCount: 1);
            Assert.AreEqual("counter", R.Resolve(in t).Id);
        }

        [Test]
        public void DominantDashCount_Returns_CycloneProfile()
        {
            var t = new WeaponTelemetry(damageDealt: 1, damageTaken: 1, magicDealt: 1, parries: 1, dashCount: 100);
            Assert.AreEqual("cyclone", R.Resolve(in t).Id);
        }

        // ---------------------------------------------------------------
        // "all metrics contribute": low secondary counters move the result
        // ---------------------------------------------------------------

        [Test]
        public void SmallSecondaryMetrics_StillContribute_ToScore()
        {
            // damageDealt: 5, dashCount: 1 — berserker is the runaway winner.
            // berserker score = 5*10 + 0 + 0 + 0 + 1*1 = 51
            // cyclone   score = 5*1  + 0 + 0 + 0 + 1*10 = 15
            var t = new WeaponTelemetry(damageDealt: 5, damageTaken: 0, magicDealt: 0, parries: 0, dashCount: 1);
            Assert.AreEqual("berserker", R.Resolve(in t).Id);
        }

        [Test]
        public void SecondaryMetric_Outweighs_PrimaryAtLowMagnitude()
        {
            // damageDealt: 2, dashCount: 3 — cyclone's heavier dash weight
            // beats berserker's small lead on damageDealt.
            // berserker = 2*10 + 0 + 0 + 0 + 3*1  = 23
            // cyclone   = 2*1  + 0 + 0 + 0 + 3*10 = 32
            var t = new WeaponTelemetry(damageDealt: 2, damageTaken: 0, magicDealt: 0, parries: 0, dashCount: 3);
            Assert.AreEqual("cyclone", R.Resolve(in t).Id);
        }

        // ---------------------------------------------------------------
        // Tie resolution by Priority
        // ---------------------------------------------------------------

        [Test]
        public void Ties_BreakByPriority_BerserkerOverBulwark()
        {
            // damageDealt == damageTaken — berserker and bulwark tie on score;
            // berserker has the higher Priority (50 > 40) and wins.
            var t = new WeaponTelemetry(damageDealt: 50, damageTaken: 50, magicDealt: 0, parries: 0, dashCount: 0);
            Assert.AreEqual("berserker", R.Resolve(in t).Id);
        }

        [Test]
        public void Ties_BreakByPriority_BulwarkOverArcane()
        {
            // damageTaken == magicDealt — bulwark and arcane tie; bulwark Priority
            // (40) > arcane (30) → bulwark wins.
            var t = new WeaponTelemetry(damageDealt: 0, damageTaken: 50, magicDealt: 50, parries: 0, dashCount: 0);
            Assert.AreEqual("bulwark", R.Resolve(in t).Id);
        }

        [Test]
        public void AllEqualNonZero_PicksHighestPriority_Berserker()
        {
            // (1,1,1,1,1) — every non-default profile scores exactly 15 (rows
            // sum to 15 by design). Priority breaks the tie → berserker (50).
            var t = new WeaponTelemetry(damageDealt: 1, damageTaken: 1, magicDealt: 1, parries: 1, dashCount: 1);
            Assert.AreEqual("berserker", R.Resolve(in t).Id);
        }

        [Test]
        public void OnlyOneNonZero_PicksProfile_EvenAtMinimum()
        {
            // No threshold: any non-zero counter triggers a non-default profile.
            var t = new WeaponTelemetry(damageDealt: 0, damageTaken: 0, magicDealt: 0, parries: 0, dashCount: 1);
            Assert.AreEqual("cyclone", R.Resolve(in t).Id);
        }

        // ---------------------------------------------------------------
        // Determinism + profile-identity stability
        // ---------------------------------------------------------------

        [Test]
        public void Determinism_SameInput_SameOutput()
        {
            var t = new WeaponTelemetry(damageDealt: 17, damageTaken: 23, magicDealt: 29, parries: 11, dashCount: 5);
            var a = R.Resolve(in t);
            var b = R.Resolve(in t);
            Assert.AreEqual(a, b);
            Assert.AreSame(a, b, "same resolver returns the same profile instance");
        }

        [Test]
        public void Determinism_FreshResolver_AgreesOnId()
        {
            var t = new WeaponTelemetry(damageDealt: 17, damageTaken: 23, magicDealt: 29, parries: 11, dashCount: 5);
            var a = R.Resolve(in t);
            var b = new WeaponResolver().Resolve(in t);
            Assert.AreEqual(a.Id, b.Id, "fresh resolver instance must produce the same Id");
            Assert.AreEqual(a,     b,    "and the profile is equal by Id");
        }

        [Test]
        public void Profiles_Catalogue_IncludesDefault()
        {
            // Catalogue contract: default is exposed and appears in the profile list.
            Assert.Contains(R.DefaultProfile, (System.Collections.ICollection)R.Profiles);
        }
    }
}
