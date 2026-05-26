using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ChaosWorld.Gameplay.Combat;

namespace ChaosWorld.Gameplay.Combat.Tests
{
    public sealed class HitResolverTests
    {
        private static AttackDefinition Def(HitboxShape shape, float range) =>
            new AttackDefinition(
                id:            "x",
                baseDamage:    1,
                windupTicks:   0L,
                activeTicks:   1L,
                recoveryTicks: 0L,
                cooldownTicks: 0L,
                hitbox:        shape,
                range:         range);

        // ---------------- Targeting (pure) ----------------

        [Test]
        public void Targeting_RejectsSameFaction()
        {
            var a = new TestEntity("a", Faction.Player);
            var b = new TestEntity("b", Faction.Player);
            Assert.IsFalse(Targeting.IsValidTarget(a, b));
        }

        [Test]
        public void Targeting_RejectsNeutral()
        {
            var a = new TestEntity("a", Faction.Player);
            var b = new TestEntity("b", Faction.Neutral);
            Assert.IsFalse(Targeting.IsValidTarget(a, b));
        }

        [Test]
        public void Targeting_AcceptsDifferentFaction()
        {
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy);
            Assert.IsTrue(Targeting.IsValidTarget(hero, goblin));
        }

        [Test]
        public void Targeting_RejectsDeadTarget()
        {
            var hero   = new TestEntity("hero", Faction.Player);
            var goblin = new TestEntity("g1",   Faction.Enemy, health: 1);
            goblin.ReceiveDamage(99);
            Assert.IsFalse(Targeting.IsValidTarget(hero, goblin));
        }

        // ---------------- Hitbox shapes ----------------

        [Test]
        public void Hitbox_Radius_CirclesAttacker()
        {
            var hero  = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f);
            var def   = Def(HitboxShape.Radius, range: 3f);

            var near  = new TestEntity("g1", Faction.Enemy, posX: 2f, posY: 0f);
            var atRim = new TestEntity("g2", Faction.Enemy, posX: 3f, posY: 0f);
            var far   = new TestEntity("g3", Faction.Enemy, posX: 3.1f, posY: 0f);

            Assert.IsTrue (Targeting.IsInHitbox(hero, near,  in def));
            Assert.IsTrue (Targeting.IsInHitbox(hero, atRim, in def));
            Assert.IsFalse(Targeting.IsInHitbox(hero, far,   in def));
        }

        [Test]
        public void Hitbox_Box_AxisAligned()
        {
            var hero = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f);
            var def  = Def(HitboxShape.Box, range: 2f);

            var inside  = new TestEntity("g1", Faction.Enemy, posX: 1.5f, posY: -1.5f);
            var corner  = new TestEntity("g2", Faction.Enemy, posX: 2f,   posY: 2f);
            var outside = new TestEntity("g3", Faction.Enemy, posX: 2.5f, posY: 0f);

            Assert.IsTrue (Targeting.IsInHitbox(hero, inside,  in def));
            Assert.IsTrue (Targeting.IsInHitbox(hero, corner,  in def));
            Assert.IsFalse(Targeting.IsInHitbox(hero, outside, in def));
        }

        [Test]
        public void Hitbox_ForwardLine_RequiresForwardComponent()
        {
            var hero    = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f, facingX: 1f, facingY: 0f);
            var def     = Def(HitboxShape.ForwardLine, range: 3f);

            var infront = new TestEntity("g1", Faction.Enemy, posX:  2f,  posY: 0f);
            var behind  = new TestEntity("g2", Faction.Enemy, posX: -1f,  posY: 0f);
            var sideways= new TestEntity("g3", Faction.Enemy, posX:  2f,  posY: 5f);

            Assert.IsTrue (Targeting.IsInHitbox(hero, infront,  in def));
            Assert.IsFalse(Targeting.IsInHitbox(hero, behind,   in def));
            Assert.IsFalse(Targeting.IsInHitbox(hero, sideways, in def));
        }

        // ---------------- HitResolver ----------------

        [Test]
        public void Resolve_PreservesCandidateOrder()
        {
            var hero  = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f);
            var def   = Def(HitboxShape.Radius, range: 10f);
            var atk   = new AttackRuntime(hero, def, startedAtTicks: 0L);

            var g1 = new TestEntity("g1", Faction.Enemy, posX: 1f, posY: 0f);
            var g2 = new TestEntity("g2", Faction.Enemy, posX: 2f, posY: 0f);
            var g3 = new TestEntity("g3", Faction.Enemy, posX: 3f, posY: 0f);

            var resolver = new HitResolver();
            var ids = resolver
                .Resolve(atk, new IDamageable[] { g1, g2, g3 }, nowTicks: 5L)
                .Select(c => c.Target.TargetId)
                .ToArray();

            CollectionAssert.AreEqual(new[] { "g1", "g2", "g3" }, ids);
        }

        [Test]
        public void Resolve_FiltersByFaction()
        {
            var hero  = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f);
            var def   = Def(HitboxShape.Radius, range: 10f);
            var atk   = new AttackRuntime(hero, def, startedAtTicks: 0L);

            var ally  = new TestEntity("ally",   Faction.Player, posX: 1f, posY: 0f);
            var enemy = new TestEntity("enemy",  Faction.Enemy,  posX: 1f, posY: 0f);

            var resolver = new HitResolver();
            var hits = resolver.Resolve(atk, new IDamageable[] { ally, enemy }, nowTicks: 5L).ToList();

            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual("enemy", hits[0].Target.TargetId);
        }

        [Test]
        public void Resolve_FiltersOutOfRange()
        {
            var hero = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f);
            var def  = Def(HitboxShape.Radius, range: 2f);
            var atk  = new AttackRuntime(hero, def, startedAtTicks: 0L);

            var near = new TestEntity("near", Faction.Enemy, posX: 1f, posY: 0f);
            var far  = new TestEntity("far",  Faction.Enemy, posX: 5f, posY: 0f);

            var resolver = new HitResolver();
            var hits = resolver.Resolve(atk, new IDamageable[] { near, far }, nowTicks: 5L).ToList();

            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual("near", hits[0].Target.TargetId);
        }

        [Test]
        public void Resolve_StampsTimestampAndAttackId()
        {
            var hero = new TestEntity("hero", Faction.Player);
            var def  = Def(HitboxShape.Radius, range: 5f);
            var atk  = new AttackRuntime(hero, def, startedAtTicks: 0L);

            var goblin = new TestEntity("g1", Faction.Enemy, posX: 1f, posY: 0f);

            var resolver = new HitResolver();
            var ctx = resolver
                .Resolve(atk, new IDamageable[] { goblin }, nowTicks: 42L)
                .Single();

            Assert.AreEqual("x", ctx.AttackId);
            Assert.AreEqual(42L, ctx.TimestampTicks);
            Assert.AreEqual(1,   ctx.BaseDamage);
        }
    }
}
