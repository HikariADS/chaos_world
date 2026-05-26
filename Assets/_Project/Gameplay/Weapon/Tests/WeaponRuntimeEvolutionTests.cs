using System.Linq;
using ChaosWorld.Data.Runtime;
using ChaosWorld.Gameplay.Weapon.Events;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Weapon.Tests
{
    [TestFixture]
    public sealed class WeaponRuntimeEvolutionTests
    {
        [Test]
        public void EvaluateEvolution_NotEquipped_ReturnsDefaultProfile_NoEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");

            var result = rt.EvaluateEvolution(hero,
                new WeaponTelemetry(damageDealt: 1000, 0, 0, 0, 0),
                timestampTicks: 0L);

            Assert.AreSame(rt.Resolver.DefaultProfile, result);
            Assert.AreEqual(0, bus.CountOf<WeaponEvolved>());
        }

        [Test]
        public void EvaluateEvolution_ChangesProfile_PublishesEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            var w    = new TestWeapon(id: "saber");
            var ld   = rt.Equip(hero, w, 0L);
            Assert.AreEqual("default", ld.CurrentEvolutionProfile.Id);

            var result = rt.EvaluateEvolution(hero,
                new WeaponTelemetry(damageDealt: 0, damageTaken: 0,
                                    magicDealt: 0, parries: 500, dashCount: 0),
                timestampTicks: 100L);

            Assert.AreEqual("counter", result.Id);
            Assert.AreSame(result, ld.CurrentEvolutionProfile, "loadout state updated");

            Assert.AreEqual(1, bus.CountOf<WeaponEvolved>());
            var ev = bus.Of<WeaponEvolved>().Single();
            Assert.AreEqual("default", ev.PreviousProfileId);
            Assert.AreEqual("counter", ev.CurrentProfileId);
            Assert.AreEqual("hero",    ev.UserId);
            Assert.AreEqual("saber",   ev.WeaponId);
            Assert.AreEqual(100L,      ev.TimestampTicks);
        }

        [Test]
        public void EvaluateEvolution_SameProfile_NoEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(), 0L);

            // First evaluation: switch to berserker.
            rt.EvaluateEvolution(hero,
                new WeaponTelemetry(damageDealt: 100, 0, 0, 0, 0), 1L);
            Assert.AreEqual(1, bus.CountOf<WeaponEvolved>());

            // Re-evaluate with telemetry that still resolves to berserker.
            // No event — same form.
            rt.EvaluateEvolution(hero,
                new WeaponTelemetry(damageDealt: 200, 0, 0, 0, 0), 2L);
            Assert.AreEqual(1, bus.CountOf<WeaponEvolved>(),
                "no event when the profile is unchanged");
        }

        [Test]
        public void EvaluateEvolution_ShiftsBackToDefault_WhenAllZeroAgain()
        {
            // Profile should track current dominance. If telemetry returns
            // to all-zero (fresh run / reset), the resolver returns the
            // default profile and the transition is re-published.
            var bus  = new RecordingBus();
            var rt   = new WeaponRuntime(bus);
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(), 0L);

            rt.EvaluateEvolution(hero,
                new WeaponTelemetry(0, 0, 50, 0, 0), 5L); // → arcane
            Assert.AreEqual("arcane", rt.GetLoadout(hero).CurrentEvolutionProfile.Id);

            rt.EvaluateEvolution(hero, WeaponTelemetry.Empty, 10L); // → default
            Assert.AreEqual("default", rt.GetLoadout(hero).CurrentEvolutionProfile.Id);

            Assert.AreEqual(2, bus.CountOf<WeaponEvolved>());
            var transitions = bus.Of<WeaponEvolved>().ToArray();
            Assert.AreEqual("default", transitions[0].PreviousProfileId);
            Assert.AreEqual("arcane",  transitions[0].CurrentProfileId);
            Assert.AreEqual("arcane",  transitions[1].PreviousProfileId);
            Assert.AreEqual("default", transitions[1].CurrentProfileId);
        }

        [Test]
        public void EvaluateEvolution_FromTelemetryState_AdapterPreservesFieldMeaning()
        {
            // Verify the Data.Runtime.TelemetryState → WeaponTelemetry adapter
            // preserves field meaning. Indirect via resolver outcome.
            var rt   = new WeaponRuntime(new RecordingBus());
            var hero = new TestUser("hero");
            rt.Equip(hero, new TestWeapon(), 0L);

            var state = new TelemetryState(
                damageDealt: 0,
                damageTaken: 0,
                magicDealt:  77,
                parries:     0,
                dashCount:   0);
            var tel = WeaponTelemetry.FromState(state);

            var result = rt.EvaluateEvolution(hero, in tel, 1L);
            Assert.AreEqual("arcane", result.Id);
        }
    }
}
