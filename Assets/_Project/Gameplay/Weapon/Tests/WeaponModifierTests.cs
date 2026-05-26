using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Weapon.Tests
{
    [TestFixture]
    public sealed class WeaponModifierTests
    {
        [Test]
        public void Identity_IsStatNeutral()
        {
            var id = WeaponModifier.Identity;
            Assert.AreEqual(0,   id.DamageFlat);
            Assert.AreEqual(100, id.DamagePercent);
            Assert.AreEqual(100, id.RangePercent);
            Assert.AreEqual(100, id.CooldownPercent);
        }

        [Test]
        public void Ctor_NegativePercents_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponModifier(0, -1, 100, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponModifier(0, 100, -1, 100));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeaponModifier(0, 100, 100, -1));
        }

        [Test]
        public void ForTier_MonotonicDamageScaling()
        {
            int mundane       = WeaponModifier.ForTier(WeaponTier.Mundane).DamagePercent;
            int refined       = WeaponModifier.ForTier(WeaponTier.Refined).DamagePercent;
            int mastercrafted = WeaponModifier.ForTier(WeaponTier.Mastercrafted).DamagePercent;
            int legendary     = WeaponModifier.ForTier(WeaponTier.Legendary).DamagePercent;
            int mythic        = WeaponModifier.ForTier(WeaponTier.Mythic).DamagePercent;
            Assert.IsTrue(mundane       < refined,       "Refined > Mundane");
            Assert.IsTrue(refined       < mastercrafted, "Mastercrafted > Refined");
            Assert.IsTrue(mastercrafted < legendary,     "Legendary > Mastercrafted");
            Assert.IsTrue(legendary     < mythic,        "Mythic > Legendary");
        }

        [Test]
        public void ForTier_MonotonicCooldownScaling_Faster()
        {
            int mundane       = WeaponModifier.ForTier(WeaponTier.Mundane).CooldownPercent;
            int refined       = WeaponModifier.ForTier(WeaponTier.Refined).CooldownPercent;
            int mastercrafted = WeaponModifier.ForTier(WeaponTier.Mastercrafted).CooldownPercent;
            int legendary     = WeaponModifier.ForTier(WeaponTier.Legendary).CooldownPercent;
            int mythic        = WeaponModifier.ForTier(WeaponTier.Mythic).CooldownPercent;
            Assert.IsTrue(refined       < mundane);
            Assert.IsTrue(mastercrafted < refined);
            Assert.IsTrue(legendary     < mastercrafted);
            Assert.IsTrue(mythic        < legendary);
        }

        [Test]
        public void Combine_IdentityIsNeutral_OnEitherSide()
        {
            var legendary = WeaponModifier.ForTier(WeaponTier.Legendary);
            var identity  = WeaponModifier.Identity;
            Assert.AreEqual(legendary, WeaponModifier.Combine(in legendary, in identity), "right-identity");
            Assert.AreEqual(legendary, WeaponModifier.Combine(in identity, in legendary), "left-identity");
        }

        [Test]
        public void Combine_PercentsMultiply_DamageFlatAdds()
        {
            // a: (+2, ×120%, ×100%, ×100%)
            // b: (+3, ×150%, ×110%, ×80%)
            var a = new WeaponModifier(2, 120, 100, 100);
            var b = new WeaponModifier(3, 150, 110, 80);

            var c = WeaponModifier.Combine(in a, in b);

            Assert.AreEqual(5,   c.DamageFlat,      "flat damage adds");
            Assert.AreEqual(180, c.DamagePercent,   "120 * 150 / 100 = 180");
            Assert.AreEqual(110, c.RangePercent,    "100 * 110 / 100 = 110");
            Assert.AreEqual(80,  c.CooldownPercent, "100 * 80  / 100 = 80");
        }

        [Test]
        public void Combine_IntegerTruncation_IsDeterministic()
        {
            // 105 * 105 / 100 = 11025 / 100 = 110 (truncated, NOT 110.25).
            var a = new WeaponModifier(0, 105, 105, 105);
            var c = WeaponModifier.Combine(in a, in a);
            Assert.AreEqual(110, c.DamagePercent);
            Assert.AreEqual(110, c.RangePercent);
            Assert.AreEqual(110, c.CooldownPercent);
        }
    }
}
