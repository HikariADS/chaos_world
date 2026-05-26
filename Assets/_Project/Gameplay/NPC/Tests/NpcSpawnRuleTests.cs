using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    public class NpcSpawnRuleTests
    {
        [Test]
        public void Ctor_RejectsBadValues()
        {
            Assert.Throws<ArgumentException>          (() => new NpcSpawnRule(null, 50, 0, 0));
            Assert.Throws<ArgumentException>          (() => new NpcSpawnRule("",   50, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcSpawnRule("id", -1, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcSpawnRule("id", 101, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcSpawnRule("id", 50, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcSpawnRule("id", 50, 0, -1));
        }

        [Test]
        public void Ctor_StoresFields()
        {
            var r = new NpcSpawnRule("npc", 75, 3, 12);
            Assert.AreEqual("npc", r.NpcId);
            Assert.AreEqual(75, r.BaseSpawnChancePercent);
            Assert.AreEqual(3L, r.KillsBeforePenalty);
            Assert.AreEqual(12, r.PenaltyPerKillPercent);
        }

        [Test]
        public void Equality_ByValue()
        {
            var a = new NpcSpawnRule("npc", 60, 2, 10);
            var b = new NpcSpawnRule("npc", 60, 2, 10);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
            Assert.AreNotEqual(a, new NpcSpawnRule("other", 60, 2, 10));
        }
    }

    public class NpcProfileTests
    {
        private static NpcDefinition Def(string id) =>
            new NpcDefinition(id, "name-" + id, new List<NpcOffer>());

        [Test]
        public void Ctor_RequiresId()
        {
            Assert.Throws<ArgumentException>(() => new NpcProfile(null, new[] { Def("x") }, Array.Empty<NpcSpawnRule>()));
            Assert.Throws<ArgumentException>(() => new NpcProfile("",   new[] { Def("x") }, Array.Empty<NpcSpawnRule>()));
        }

        [Test]
        public void Ctor_RejectsDuplicateDefinitions()
        {
            var defs = new[] { Def("x"), Def("x") };
            Assert.Throws<ArgumentException>(() => new NpcProfile("p", defs, Array.Empty<NpcSpawnRule>()));
        }

        [Test]
        public void Ctor_RejectsSpawnRuleForUnknownNpc()
        {
            var defs  = new[] { Def("x") };
            var rules = new[] { new NpcSpawnRule("not-x", 10, 0, 0) };
            Assert.Throws<ArgumentException>(() => new NpcProfile("p", defs, rules));
        }

        [Test]
        public void Ctor_RejectsDuplicateSpawnRules()
        {
            var defs  = new[] { Def("x") };
            var rules = new[]
            {
                new NpcSpawnRule("x", 10, 0, 0),
                new NpcSpawnRule("x", 20, 0, 0),
            };
            Assert.Throws<ArgumentException>(() => new NpcProfile("p", defs, rules));
        }

        [Test]
        public void TryGet_HitsAndMisses()
        {
            var profile = new NpcProfile(
                "p",
                new[] { Def("x"), Def("y") },
                new[] { new NpcSpawnRule("x", 10, 0, 0) });

            Assert.IsTrue (profile.TryGetDefinition("x", out var dx)); Assert.AreEqual("x", dx.Id);
            Assert.IsTrue (profile.TryGetDefinition("y", out var dy)); Assert.AreEqual("y", dy.Id);
            Assert.IsFalse(profile.TryGetDefinition("z", out _));
            Assert.IsFalse(profile.TryGetDefinition(null, out _));

            Assert.IsTrue (profile.TryGetSpawnRule("x", out var rx)); Assert.AreEqual(10, rx.BaseSpawnChancePercent);
            Assert.IsFalse(profile.TryGetSpawnRule("y", out _), "y has no spawn rule");
            Assert.IsFalse(profile.TryGetSpawnRule(null, out _));
        }

        [Test]
        public void Default_ContainsCanonicalArchetypes()
        {
            var profile = NpcProfile.Default();
            Assert.AreEqual("default", profile.Id);
            Assert.IsTrue(profile.TryGetDefinition("merchant",   out _));
            Assert.IsTrue(profile.TryGetDefinition("blacksmith", out _));
            Assert.IsTrue(profile.TryGetSpawnRule ("merchant",   out _));
            Assert.IsTrue(profile.TryGetSpawnRule ("blacksmith", out _));
        }
    }
}
