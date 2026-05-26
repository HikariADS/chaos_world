using NUnit.Framework;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Data.Tests
{
    public sealed class WeaponStateTests
    {
        [Test]
        public void Empty_HasSafeDefaults()
        {
            var w = WeaponState.Empty;

            Assert.AreEqual(string.Empty, w.BaseId);
            Assert.AreEqual(0, w.Tier);
            Assert.AreEqual(string.Empty, w.EvolutionId);
            Assert.AreSame(TelemetryState.Empty, w.Telemetry);
        }

        [Test]
        public void Constructor_FillsAllFields()
        {
            var t = new TelemetryState(damageDealt: 10);
            var w = new WeaponState(baseId: "sword", tier: 2, evolutionId: "flame", telemetry: t);

            Assert.AreEqual("sword", w.BaseId);
            Assert.AreEqual(2,       w.Tier);
            Assert.AreEqual("flame", w.EvolutionId);
            Assert.AreSame(t, w.Telemetry);
        }

        [Test]
        public void With_UpdatesOnlyRequestedFields()
        {
            var w1 = new WeaponState(baseId: "sword", tier: 1, evolutionId: "");
            var w2 = w1.With(tier: 3, evolutionId: "lightning");

            Assert.AreEqual("sword",     w2.BaseId);
            Assert.AreEqual(3,           w2.Tier);
            Assert.AreEqual("lightning", w2.EvolutionId);
            Assert.AreEqual(1,           w1.Tier, "original untouched");
            Assert.AreEqual(string.Empty, w1.EvolutionId);
        }

        [Test]
        public void With_TelemetryReplacement_Composes()
        {
            var w1 = new WeaponState(baseId: "axe", tier: 1);
            var newTelemetry = w1.Telemetry.With(damageDealt: 25, parries: 1);
            var w2 = w1.With(telemetry: newTelemetry);

            Assert.AreEqual(25, w2.Telemetry.DamageDealt);
            Assert.AreEqual(1,  w2.Telemetry.Parries);
            Assert.AreEqual(0,  w1.Telemetry.DamageDealt, "previous telemetry untouched");
        }
    }
}
