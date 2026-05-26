using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Ecology.Tests
{
    [TestFixture]
    public sealed class EcologyProfileTests
    {
        [Test]
        public void Ctor_RequiresId()
        {
            Assert.Throws<ArgumentException>(() =>
                new EcologyProfile(null, new List<EcologyRule>()));
            Assert.Throws<ArgumentException>(() =>
                new EcologyProfile("",   new List<EcologyRule>()));
        }

        [Test]
        public void Ctor_RequiresRulesList()
        {
            Assert.Throws<ArgumentNullException>(() => new EcologyProfile("p", null));
        }

        [Test]
        public void Ctor_DefensivelyCopiesRules()
        {
            var fx   = new EcologyModifier(-10, 0, 0, 0, 0);
            var list = new List<EcologyRule>
            {
                new EcologyRule(EcologyKind.MonsterKilled, 10L, in fx),
            };
            var profile = new EcologyProfile("p", list);

            list.Clear();   // mutate the caller's list
            Assert.AreEqual(1, profile.Rules.Count, "profile must not alias caller's list");
        }

        [Test]
        public void RulesByKind_IsAscendingByThreshold()
        {
            var fx = new EcologyModifier(-10, 0, 0, 0, 0);
            var rules = new List<EcologyRule>
            {
                // Intentionally out of order on input.
                new EcologyRule(EcologyKind.MonsterKilled, 200L, in fx),
                new EcologyRule(EcologyKind.MonsterKilled,  10L, in fx),
                new EcologyRule(EcologyKind.MonsterKilled,  50L, in fx),
            };
            var profile = new EcologyProfile("p", rules);
            var grouped = profile.RulesByKind[EcologyKind.MonsterKilled];

            Assert.AreEqual(3, grouped.Count);
            Assert.AreEqual( 10L, grouped[0].Threshold);
            Assert.AreEqual( 50L, grouped[1].Threshold);
            Assert.AreEqual(200L, grouped[2].Threshold);
        }

        [Test]
        public void RulesByKind_EmptyListForKindWithoutRules()
        {
            var profile = new EcologyProfile("p", new List<EcologyRule>());
            foreach (EcologyKind k in Enum.GetValues(typeof(EcologyKind)))
            {
                Assert.IsNotNull(profile.RulesByKind[k]);
                Assert.AreEqual(0, profile.RulesByKind[k].Count);
            }
        }

        [Test]
        public void Default_CoversAllFourKinds()
        {
            var p = EcologyProfile.Default();
            Assert.AreEqual("default", p.Id);
            foreach (EcologyKind k in Enum.GetValues(typeof(EcologyKind)))
                Assert.Greater(p.RulesByKind[k].Count, 0, "default profile must author rules for every kind");
        }
    }
}
