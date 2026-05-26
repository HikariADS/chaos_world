using System;
using System.Linq;
using ChaosWorld.Gameplay.Weapon.Events;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Weapon.Tests
{
    [TestFixture]
    public sealed class WeaponRuntimeEquipTests
    {
        [Test]
        public void Ctor_NullBus_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new WeaponRuntime(null));
        }

        [Test]
        public void Equip_NullArgs_Throw()
        {
            var rt   = new WeaponRuntime(new RecordingBus());
            var hero = new TestUser("hero");
            var w    = new TestWeapon();

            Assert.Throws<ArgumentNullException>(() => rt.Equip(null, w,    0L));
            Assert.Throws<ArgumentNullException>(() => rt.Equip(hero, null, 0L));
        }

        [Test]
        public void Equip_EmptyUserId_Throws()
        {
            var rt = new WeaponRuntime(new RecordingBus());
            Assert.Throws<ArgumentException>(() => rt.Equip(new TestUser(""), new TestWeapon(), 0L));
        }

        [Test]
        public void Equip_FirstTime_StartsOnDefaultProfile_PublishesEquipped()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            var w    = new TestWeapon(id: "saber", tier: WeaponTier.Refined);

            var loadout = rt.Equip(hero, w, timestampTicks: 100L);

            Assert.IsNotNull(loadout);
            Assert.AreSame(hero, loadout.User);
            Assert.AreSame(w,    loadout.Weapon);
            Assert.AreSame(rt.Resolver.DefaultProfile, loadout.CurrentEvolutionProfile,
                "fresh loadout starts on the resolver's default profile");
            Assert.AreEqual("default", loadout.CurrentEvolutionProfile.Id);
            Assert.AreEqual(100L, loadout.NextReadyTicks, "ready immediately on equip");
            Assert.IsTrue(loadout.IsReady(100L));

            Assert.AreEqual(0, bus.CountOf<WeaponUnequipped>());
            Assert.AreEqual(1, bus.CountOf<WeaponEquipped>());

            var ev = bus.Of<WeaponEquipped>().Single();
            Assert.AreEqual("hero",                 ev.UserId);
            Assert.AreEqual("saber",                ev.WeaponId);
            Assert.AreEqual(WeaponTier.Refined,     ev.Tier);
            Assert.AreEqual(100L,                   ev.TimestampTicks);
        }

        [Test]
        public void Equip_OverExisting_PublishesUnequipFirst_ThenEquip()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            var a    = new TestWeapon(id: "saber");
            var b    = new TestWeapon(id: "axe");

            rt.Equip(hero, a, 0L);
            rt.Equip(hero, b, 50L);

            Assert.AreEqual(1, bus.CountOf<WeaponUnequipped>());
            Assert.AreEqual(2, bus.CountOf<WeaponEquipped>());

            var log = bus.Log;
            Assert.IsInstanceOf<WeaponEquipped>  (log[0]);
            Assert.IsInstanceOf<WeaponUnequipped>(log[1]);
            Assert.IsInstanceOf<WeaponEquipped>  (log[2]);

            var off = (WeaponUnequipped)log[1];
            Assert.AreEqual("saber", off.WeaponId, "old weapon id is carried by the Unequipped event");

            var current = rt.GetLoadout(hero);
            Assert.AreSame(b, current.Weapon);
            Assert.AreSame(rt.Resolver.DefaultProfile, current.CurrentEvolutionProfile,
                "re-equipping resets the profile to default");
        }

        [Test]
        public void Unequip_NotEquipped_ReturnsFalse_NoEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");

            Assert.IsFalse(rt.Unequip(hero, 5L));
            Assert.AreEqual(0, bus.CountOf<WeaponUnequipped>());
        }

        [Test]
        public void Unequip_Equipped_RemovesLoadout_PublishesEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            var w    = new TestWeapon(id: "saber");

            rt.Equip(hero, w, 0L);
            Assert.IsTrue(rt.Unequip(hero, 10L));

            Assert.IsNull(rt.GetLoadout(hero));
            Assert.AreEqual(1, bus.CountOf<WeaponUnequipped>());

            var ev = bus.Of<WeaponUnequipped>().Single();
            Assert.AreEqual("hero",  ev.UserId);
            Assert.AreEqual("saber", ev.WeaponId);
            Assert.AreEqual(10L,     ev.TimestampTicks);
        }

        [Test]
        public void GetLoadout_NotEquipped_ReturnsNull()
        {
            var rt   = new WeaponRuntime(new RecordingBus());
            Assert.IsNull(rt.GetLoadout(new TestUser("ghost")));
        }
    }
}
