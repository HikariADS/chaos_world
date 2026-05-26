using NUnit.Framework;
using ChaosWorld.Gameplay.Combat;

namespace ChaosWorld.Gameplay.Combat.Tests
{
    public sealed class DamageSystemTests
    {
        private static DamageContext Ctx(
            IAttacker   attacker,
            IDamageable target,
            int         baseDamage = 4,
            bool        crit       = false,
            long        timestamp  = 100L) =>
            new DamageContext(
                attacker:        attacker,
                target:          target,
                attackId:        "slash",
                baseDamage:      baseDamage,
                isCritical:      crit,
                source:          DamageSource.Melee,
                timestampTicks:  timestamp);

        [Test]
        public void Apply_ReducesHealth_ByBaseDamage()
        {
            var sys     = new DamageSystem();
            var hero    = new TestEntity("hero", Faction.Player);
            var goblin  = new TestEntity("g1",   Faction.Enemy, health: 10);

            var r = sys.Apply(Ctx(hero, goblin, baseDamage: 3));

            Assert.AreEqual(3, r.FinalDamage);
            Assert.AreEqual(7, goblin.Health);
            Assert.IsFalse(r.WasIframed);
            Assert.IsFalse(r.WasParried);
            Assert.IsFalse(r.TargetDowned);
            Assert.IsTrue (r.Connected);
        }

        [Test]
        public void Apply_Critical_DoublesDamage()
        {
            var sys    = new DamageSystem();
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy, health: 10);

            var r = sys.Apply(Ctx(hero, goblin, baseDamage: 3, crit: true));

            Assert.AreEqual(6, r.FinalDamage);
            Assert.AreEqual(4, goblin.Health);
            Assert.IsTrue(r.IsCritical);
        }

        [Test]
        public void Apply_Iframed_NoDamage_WasIframedTrue()
        {
            var sys    = new DamageSystem();
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy, health: 10);
            goblin.GrantIframes(untilTicks: 200L);

            var r = sys.Apply(Ctx(hero, goblin, baseDamage: 5));

            Assert.AreEqual(0, r.FinalDamage);
            Assert.AreEqual(10, goblin.Health);
            Assert.IsTrue (r.WasIframed);
            Assert.IsFalse(r.Connected);
        }

        [Test]
        public void Apply_DamageGreaterThanHealth_ClampsAtZero_AndDowns()
        {
            var sys    = new DamageSystem();
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy, health: 3);

            var r = sys.Apply(Ctx(hero, goblin, baseDamage: 10));

            Assert.AreEqual(10, r.FinalDamage);
            Assert.AreEqual(0,  goblin.Health);
            Assert.IsTrue (r.TargetDowned);
            Assert.IsFalse(goblin.IsAlive);
        }

        [Test]
        public void Apply_OnAlreadyDeadTarget_IsNoOp()
        {
            var sys    = new DamageSystem();
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy, health: 1);
            sys.Apply(Ctx(hero, goblin, baseDamage: 10));

            var r = sys.Apply(Ctx(hero, goblin, baseDamage: 99));

            Assert.AreEqual(0, r.FinalDamage);
            Assert.IsFalse(r.TargetDowned);
            Assert.AreEqual(0, goblin.Health);
        }

        [Test]
        public void Apply_NegativeBaseDamage_IsClampedToZero()
        {
            var sys    = new DamageSystem();
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy, health: 10);

            var r = sys.Apply(Ctx(hero, goblin, baseDamage: -3));

            Assert.AreEqual(0,  r.FinalDamage);
            Assert.AreEqual(10, goblin.Health);
        }

        [Test]
        public void Parried_ZeroDamage_NoMutation_WasParriedTrue()
        {
            var sys    = new DamageSystem();
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy, health: 10);

            var r = sys.Parried(Ctx(hero, goblin, baseDamage: 5));

            Assert.AreEqual(0,  r.FinalDamage);
            Assert.AreEqual(10, goblin.Health);
            Assert.IsTrue (r.WasParried);
            Assert.IsFalse(r.Connected);
        }
    }
}
