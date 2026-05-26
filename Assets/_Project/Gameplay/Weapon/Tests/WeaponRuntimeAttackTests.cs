using System.Linq;
using ChaosWorld.Gameplay.Weapon.Events;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Weapon.Tests
{
    [TestFixture]
    public sealed class WeaponRuntimeAttackTests
    {
        [Test]
        public void Attack_NotEquipped_ReturnsNull_NoEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");

            var ctx = rt.Attack(hero, timestampTicks: 0L);

            Assert.IsNull(ctx);
            Assert.AreEqual(0, bus.CountOf<WeaponAttackPerformed>());
        }

        [Test]
        public void Attack_MundaneDefaultProfile_EffectiveStats_AreBaseValues()
        {
            // Mundane tier → identity. Default profile → identity stats, no mechanics.
            // Effective values == base values.
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            var w = new TestWeapon(
                id:           "saber",
                tier:         WeaponTier.Mundane,
                baseDamage:   10,
                baseRange:    100,
                baseCooldown: 60L);
            rt.Equip(hero, w, 0L);

            var ctx = rt.Attack(hero, 0L);

            Assert.IsNotNull(ctx);
            Assert.AreEqual(10,                   ctx.Value.EffectiveDamage);
            Assert.AreEqual(100,                  ctx.Value.EffectiveRange);
            Assert.AreEqual(60L,                  ctx.Value.EffectiveCooldownTicks);
            Assert.AreEqual(WeaponMechanics.None, ctx.Value.Mechanics);
            Assert.AreEqual("default",            ctx.Value.ProfileId);
            Assert.AreEqual(WeaponTier.Mundane,   ctx.Value.Tier);
            Assert.AreEqual("hero",               ctx.Value.UserId);
            Assert.AreEqual("saber",              ctx.Value.WeaponId);

            var ev = bus.Of<WeaponAttackPerformed>().Single();
            Assert.AreEqual(10,                   ev.Damage);
            Assert.AreEqual(100,                  ev.Range);
            Assert.AreEqual(60L,                  ev.CooldownTicks);
            Assert.AreEqual(WeaponMechanics.None, ev.Mechanics);
            Assert.AreEqual("default",            ev.ProfileId);
        }

        [Test]
        public void Attack_OnCooldown_ReturnsNull_NoEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(baseCooldown: 60L), 0L);

            var first  = rt.Attack(hero, 0L);
            Assert.IsNotNull(first);

            var second = rt.Attack(hero, 30L);
            Assert.IsNull(second, "second swing must be cooldown-gated");

            Assert.AreEqual(1, bus.CountOf<WeaponAttackPerformed>(),
                "no event for the suppressed swing");
        }

        [Test]
        public void Attack_AfterCooldown_Succeeds_AgainEventPublished()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(baseCooldown: 60L), 0L);

            rt.Attack(hero, 0L);
            var third = rt.Attack(hero, 60L);

            Assert.IsNotNull(third, "ready precisely at NextReadyTicks");
            Assert.AreEqual(2, bus.CountOf<WeaponAttackPerformed>());
        }

        [Test]
        public void Attack_LegendaryTier_AppliesStatModifiers()
        {
            // Legendary: damageFlat=+2, dmg%=150, rng%=120, cd%=85.
            // Default profile contributes identity (no stat / mechanic change).
            // With base 10/100/60:
            //   effDmg = (10 + 2) * 150 / 100 = 18
            //   effRng = 100 * 120 / 100 = 120
            //   effCd  = 60 * 85 / 100 = 51 (integer truncate)
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(tier: WeaponTier.Legendary,
                                          baseDamage: 10,
                                          baseRange: 100,
                                          baseCooldown: 60L), 0L);

            var ctx = rt.Attack(hero, 0L);
            Assert.IsNotNull(ctx);
            Assert.AreEqual(18,  ctx.Value.EffectiveDamage);
            Assert.AreEqual(120, ctx.Value.EffectiveRange);
            Assert.AreEqual(51L, ctx.Value.EffectiveCooldownTicks);
            Assert.AreEqual(WeaponMechanics.None, ctx.Value.Mechanics,
                "default profile carries no mechanics; tier alone never grants any");
        }

        [Test]
        public void Attack_ProfileMechanics_FlowIntoContextAndEvent()
        {
            // Mundane + cyclone profile (dashCount-dominant).
            // Cyclone mechanics = GrantsIframes | DashChain.
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(tier: WeaponTier.Mundane), 0L);

            rt.EvaluateEvolution(hero,
                new WeaponTelemetry(0, 0, 0, 0, dashCount: 999),
                timestampTicks: 1L);

            var ctx = rt.Attack(hero, 2L);

            Assert.IsNotNull(ctx);
            Assert.AreEqual("cyclone", ctx.Value.ProfileId);
            Assert.AreEqual(WeaponMechanics.GrantsIframes | WeaponMechanics.DashChain,
                            ctx.Value.Mechanics);

            var perf = bus.Of<WeaponAttackPerformed>().Single();
            Assert.AreEqual(WeaponMechanics.GrantsIframes | WeaponMechanics.DashChain,
                            perf.Mechanics);
            Assert.AreEqual("cyclone", perf.ProfileId);
        }

        [Test]
        public void Attack_ProfileStatModifier_StacksOnTopOfTier()
        {
            // Mundane tier + berserker profile (damage-dominant).
            // Mundane is identity, so the modifier on the context equals
            // berserker's modifier: damageFlat=+2, dmg%=130, rng%=100, cd%=100.
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(
                tier:         WeaponTier.Mundane,
                baseDamage:   10,
                baseRange:    100,
                baseCooldown: 60L), 0L);

            rt.EvaluateEvolution(hero,
                new WeaponTelemetry(damageDealt: 500, 0, 0, 0, 0),
                timestampTicks: 1L);

            var ctx = rt.Attack(hero, 2L);
            Assert.IsNotNull(ctx);
            Assert.AreEqual("berserker", ctx.Value.ProfileId);
            // effDmg = (10 + 2) * 130 / 100 = 15
            // effRng = 100 * 100 / 100 = 100
            // effCd  = 60  * 100 / 100 = 60
            Assert.AreEqual(15,  ctx.Value.EffectiveDamage);
            Assert.AreEqual(100, ctx.Value.EffectiveRange);
            Assert.AreEqual(60L, ctx.Value.EffectiveCooldownTicks);
            Assert.AreEqual(WeaponMechanics.PiercesArmor, ctx.Value.Mechanics);
        }

        [Test]
        public void Attack_UpdatesLoadoutCooldownState()
        {
            var bus     = new RecordingBus();
            var rt      = new WeaponRuntime(bus);
            var hero    = new TestUser("hero");
            var loadout = rt.Equip(hero, new TestWeapon(baseCooldown: 100L), 0L);
            Assert.IsTrue(loadout.IsReady(0L));

            rt.Attack(hero, 10L);
            Assert.AreEqual(10L,  loadout.LastAttackTicks);
            Assert.AreEqual(110L, loadout.NextReadyTicks);
            Assert.IsFalse(loadout.IsReady(50L));
            Assert.IsTrue (loadout.IsReady(110L));
        }

        [Test]
        public void Attack_ZeroBaseValues_StayZero_AfterModifiers()
        {
            // Mundane + default profile, base values all zero — multipliers can't
            // produce something from nothing.
            var rt   = new WeaponRuntime(new RecordingBus());
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(tier: WeaponTier.Mundane,
                                          baseDamage: 0,
                                          baseRange: 0,
                                          baseCooldown: 0L), 0L);

            var ctx = rt.Attack(hero, 0L);
            Assert.IsNotNull(ctx);
            Assert.AreEqual(0,  ctx.Value.EffectiveDamage);
            Assert.AreEqual(0,  ctx.Value.EffectiveRange);
            Assert.AreEqual(0L, ctx.Value.EffectiveCooldownTicks);
        }

        [Test]
        public void Attack_Deterministic_SameInputs_SameOutput()
        {
            WeaponContext Run(long t)
            {
                var rt = new WeaponRuntime(new RecordingBus());
                var u  = new TestUser("hero");
                rt.Equip(u, new TestWeapon(tier: WeaponTier.Mastercrafted), 0L);
                rt.EvaluateEvolution(u,
                    new WeaponTelemetry(damageDealt: 200, damageTaken: 10,
                                        magicDealt: 0, parries: 0, dashCount: 0),
                    timestampTicks: 1L);
                return rt.Attack(u, t).Value;
            }
            var a = Run(50L);
            var b = Run(50L);
            Assert.AreEqual(a, b, "identical inputs must produce identical contexts");
        }
    }
}
