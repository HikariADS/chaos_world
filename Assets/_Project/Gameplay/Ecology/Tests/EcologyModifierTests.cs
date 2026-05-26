using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Ecology.Tests
{
    [TestFixture]
    public sealed class EcologyModifierTests
    {
        // ---------- Neutral / Identity ----------

        [Test]
        public void Neutral_IsAllOneHundred()
        {
            var n = EcologyModifier.Neutral;
            Assert.AreEqual(100, n.SpawnRatePercent);
            Assert.AreEqual(100, n.StrengthPercent);
            Assert.AreEqual(100, n.DensityPercent);
            Assert.AreEqual(100, n.NpcAppearancePercent);
            Assert.AreEqual(100, n.StructureChancePercent);
        }

        [Test]
        public void Identity_IsAllZero_AdditiveZero()
        {
            var i = EcologyModifier.Identity;
            Assert.AreEqual(0, i.SpawnRatePercent);
            Assert.AreEqual(0, i.StrengthPercent);
            Assert.AreEqual(0, i.DensityPercent);
            Assert.AreEqual(0, i.NpcAppearancePercent);
            Assert.AreEqual(0, i.StructureChancePercent);

            var n        = EcologyModifier.Neutral;
            var identity = EcologyModifier.Identity;
            Assert.AreEqual(n, n.Combine(in identity), "adding Identity must be a no-op");
        }

        // ---------- Combine ----------

        [Test]
        public void Combine_IsFieldwiseIntegerAddition()
        {
            var a = new EcologyModifier(100, 100, 100, 100, 100);
            var b = new EcologyModifier(-10,   5, -20,  -3,  15);
            var r = a.Combine(in b);

            Assert.AreEqual(90,  r.SpawnRatePercent);
            Assert.AreEqual(105, r.StrengthPercent);
            Assert.AreEqual(80,  r.DensityPercent);
            Assert.AreEqual(97,  r.NpcAppearancePercent);
            Assert.AreEqual(115, r.StructureChancePercent);
        }

        [Test]
        public void Combine_IsAssociativeAndCommutative()
        {
            var a = new EcologyModifier(  5,  -3,  10,  -7,  12);
            var b = new EcologyModifier(-15,   8, -20,   4,  -6);
            var c = new EcologyModifier(  3,  -2,   5,  -1,   9);

            var ab_c = a.Combine(in b).Combine(in c);
            var a_bc = a.Combine(b.Combine(in c));
            var ba_c = b.Combine(in a).Combine(in c);

            Assert.AreEqual(ab_c, a_bc);
            Assert.AreEqual(ab_c, ba_c);
        }

        // ---------- Clamping ----------

        [Test]
        public void ClampedToDefaultBounds_KeepsValuesInsideAuthoredFloorsAndCeilings()
        {
            var raw = new EcologyModifier(
                spawnRatePercent:        5,    // floor at 10
                strengthPercent:        20,    // floor at 50
                densityPercent:        999,    // ceiling at 200
                npcAppearancePercent:  -50,    // floor at 0
                structureChancePercent: 999);  // ceiling at 300

            var c = raw.ClampedToDefaultBounds();
            Assert.AreEqual( 10, c.SpawnRatePercent);
            Assert.AreEqual( 50, c.StrengthPercent);
            Assert.AreEqual(200, c.DensityPercent);
            Assert.AreEqual(  0, c.NpcAppearancePercent);
            Assert.AreEqual(300, c.StructureChancePercent);
        }

        [Test]
        public void ClampedToDefaultBounds_LeavesInRangeValuesAlone()
        {
            var raw = new EcologyModifier(80, 120, 90, 75, 150);
            var c   = raw.ClampedToDefaultBounds();
            Assert.AreEqual(raw, c);
        }

        // ---------- Equality ----------

        [Test]
        public void Equality_IsFieldwise()
        {
            var a = new EcologyModifier(1, 2, 3, 4, 5);
            var b = new EcologyModifier(1, 2, 3, 4, 5);
            var c = new EcologyModifier(1, 2, 3, 4, 6);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.AreNotEqual(a, c);
        }
    }

    [TestFixture]
    public sealed class EcologyRuleTests
    {
        [Test]
        public void Ctor_StoresAllFields()
        {
            var fx = new EcologyModifier(-10, 5, 0, 0, 0);
            var r  = new EcologyRule(EcologyKind.MonsterKilled, 50L, in fx);
            Assert.AreEqual(EcologyKind.MonsterKilled, r.Kind);
            Assert.AreEqual(50L,                       r.Threshold);
            Assert.AreEqual(fx,                        r.Effect);
        }

        [Test]
        public void Ctor_RejectsNegativeThreshold()
        {
            var fx = EcologyModifier.Identity;
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new EcologyRule(EcologyKind.MonsterKilled, -1L, in fx));
        }

        [Test]
        public void Equality_IsFieldwise()
        {
            var fx = new EcologyModifier(-10, 5, 0, 0, 0);
            var a  = new EcologyRule(EcologyKind.MonsterKilled, 50L, in fx);
            var b  = new EcologyRule(EcologyKind.MonsterKilled, 50L, in fx);
            var c  = new EcologyRule(EcologyKind.ResourceMined, 50L, in fx);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.AreNotEqual(a, c);
        }
    }
}
