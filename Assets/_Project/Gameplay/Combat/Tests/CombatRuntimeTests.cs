using System.Linq;
using NUnit.Framework;
using ChaosWorld.Core.Events.Domain;
using ChaosWorld.Gameplay.Combat;
using ChaosWorld.Gameplay.Combat.Events;

namespace ChaosWorld.Gameplay.Combat.Tests
{
    public sealed class CombatRuntimeTests
    {
        private static AttackDefinition MeleeDef(
            int  damage   = 4,
            long windup   = 5L,
            long active   = 1L,
            long recovery = 4L,
            long cooldown = 30L,
            float range   = 3f) =>
            new AttackDefinition(
                id:            "slash",
                baseDamage:    damage,
                windupTicks:   windup,
                activeTicks:   active,
                recoveryTicks: recovery,
                cooldownTicks: cooldown,
                hitbox:        HitboxShape.Radius,
                range:         range);

        private static (CombatRuntime rt, RecordingBus bus, TestEntity hero, TestEntity goblin) NewScene(
            int goblinHealth = 10)
        {
            var bus    = new RecordingBus();
            var rt     = new CombatRuntime(bus);
            var hero   = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f);
            var goblin = new TestEntity("g1",   Faction.Enemy,  health: goblinHealth, posX: 1f, posY: 0f);
            rt.RegisterTarget(goblin);
            return (rt, bus, hero, goblin);
        }

        // ---------------- Attack lifecycle + events ----------------

        [Test]
        public void BeginAttack_PublishesAttackStarted_BeforeWindupElapses()
        {
            var (rt, bus, hero, _) = NewScene();
            var atk = rt.BeginAttack(hero, MeleeDef());

            Assert.IsNotNull(atk);
            Assert.AreEqual(AttackPhase.Windup, atk.Phase);
            Assert.AreEqual(1, bus.CountOf<AttackStarted>());

            var ev = bus.Of<AttackStarted>().Single();
            Assert.AreEqual("hero",  ev.AttackerId);
            Assert.AreEqual("slash", ev.AttackId);
            Assert.AreEqual(0L,      ev.TimestampTicks);
        }

        [Test]
        public void Attack_ResolvesHits_OnActivePhase()
        {
            var (rt, bus, hero, goblin) = NewScene();
            var atk = rt.BeginAttack(hero, MeleeDef());

            rt.AdvanceTicks(4L); // still windup
            Assert.AreEqual(0, bus.CountOf<HitConfirmed>());

            rt.AdvanceTicks(1L); // crosses into Active at t=5
            Assert.AreEqual(1, bus.CountOf<HitConfirmed>());
            Assert.AreEqual(1, bus.CountOf<DamageDealt>());
            Assert.AreEqual(1, bus.CountOf<DamageTaken>());
            Assert.AreEqual(6, goblin.Health);
            Assert.AreEqual(1, atk.ResolvedTargets.Count);
            Assert.IsTrue(atk.HasResolvedTarget("g1"));

            rt.AdvanceTicks(5L); // through recovery to Done
            Assert.AreEqual(1, bus.CountOf<HitConfirmed>(), "hits resolve only once per target");
            Assert.AreEqual(1, bus.CountOf<AttackEnded>());
            Assert.AreEqual(0, rt.ActiveAttacks.Count, "attack removed when done");
        }

        [Test]
        public void Active_MultiTickActivePhase_DoesNotDoubleHitSameTarget()
        {
            // ActiveTicks = 5 → the hitbox stays active for 5 ticks. The
            // goblin sits inside the radius the whole time; the per-target
            // dedup must keep total hits at 1.
            var (rt, bus, hero, goblin) = NewScene();
            var atk = rt.BeginAttack(hero, MeleeDef(windup: 1L, active: 5L, recovery: 1L));

            rt.AdvanceTicks(1L); // enter Active at t=1
            Assert.AreEqual(1, bus.CountOf<HitConfirmed>());

            rt.AdvanceTicks(1L); // t=2, still Active
            rt.AdvanceTicks(1L); // t=3, still Active
            rt.AdvanceTicks(1L); // t=4, still Active
            rt.AdvanceTicks(1L); // t=5, still Active (last Active tick)

            Assert.AreEqual(1, bus.CountOf<HitConfirmed>(),
                "Active phase spans multiple ticks but each target is hit at most once");
            Assert.AreEqual(1, bus.CountOf<DamageDealt>());
            Assert.AreEqual(6, goblin.Health, "exactly one hit landed (10 - 4)");
            Assert.AreEqual(1, atk.ResolvedTargets.Count);

            rt.AdvanceTicks(5L); // through recovery to Done
            Assert.AreEqual(1, bus.CountOf<HitConfirmed>());
        }

        [Test]
        public void Active_PerTick_NewTargetRegisteredMidSwing_IsStillHit()
        {
            // A target that joins the registry mid-Active should still be
            // caught by the swing — proof that resolution runs every tick,
            // not as a one-shot.
            var bus    = new RecordingBus();
            var rt     = new CombatRuntime(bus);
            var hero   = new TestEntity("hero", Faction.Player, posX: 0f, posY: 0f);
            var first  = new TestEntity("g1",   Faction.Enemy, health: 10, posX: 1f, posY: 0f);
            rt.RegisterTarget(first);

            rt.BeginAttack(hero, MeleeDef(windup: 0L, active: 5L, recovery: 1L));
            rt.AdvanceTicks(1L); // t=1, Active
            Assert.AreEqual(1, bus.CountOf<HitConfirmed>(), "first registers immediately");

            // A second goblin walks into the hitbox during Active.
            var late = new TestEntity("g2", Faction.Enemy, health: 10, posX: 1f, posY: 0.5f);
            rt.RegisterTarget(late);

            rt.AdvanceTicks(1L); // t=2, still Active
            Assert.AreEqual(2, bus.CountOf<HitConfirmed>(), "late-comer also hit");

            rt.AdvanceTicks(10L); // wind through Recovery → Done
            Assert.AreEqual(2, bus.CountOf<HitConfirmed>(), "still no duplicates");
        }

        [Test]
        public void Attack_OnCooldown_ReturnsNull()
        {
            var (rt, _, hero, _) = NewScene();
            var first = rt.BeginAttack(hero, MeleeDef(cooldown: 30L));
            Assert.IsNotNull(first);

            rt.AdvanceTicks(5L);
            var second = rt.BeginAttack(hero, MeleeDef(cooldown: 30L));
            Assert.IsNull(second, "cooldown not yet ready");

            // Fast-forward past cooldown.
            rt.AdvanceTicks(30L);
            var third = rt.BeginAttack(hero, MeleeDef(cooldown: 30L));
            Assert.IsNotNull(third);
        }

        [Test]
        public void Attack_HitConfirmed_CarriesFinalDamage()
        {
            var (rt, bus, hero, _) = NewScene();
            rt.BeginAttack(hero, MeleeDef(damage: 7));
            rt.AdvanceTicks(5L); // Active

            var hc = bus.Of<HitConfirmed>().Single();
            Assert.AreEqual(7,       hc.FinalDamage);
            Assert.AreEqual("slash", hc.AttackId);
        }

        // ---------------- Iframes + dash ----------------

        [Test]
        public void IframedTarget_AbsorbsHit_NoDamage_NoDealtEvent()
        {
            var (rt, bus, hero, goblin) = NewScene();
            goblin.GrantIframes(untilTicks: 1_000L);

            rt.BeginAttack(hero, MeleeDef());
            rt.AdvanceTicks(5L);

            Assert.AreEqual(10, goblin.Health, "iframes absorb damage");
            Assert.AreEqual(0,  bus.CountOf<HitConfirmed>());
            Assert.AreEqual(0,  bus.CountOf<DamageDealt>());
        }

        [Test]
        public void BeginDash_GrantsIframes_AndPublishesDashUsed_AndIframesGranted()
        {
            var (rt, bus, hero, _) = NewScene();
            var ok = rt.BeginDash(
                actor:         hero,
                directionX:    1f, directionY: 0f, distance: 3f,
                iframeTicks:   20L,
                cooldownTicks: 50L);

            Assert.IsTrue(ok);
            Assert.IsTrue(hero.IsIframed);
            Assert.AreEqual(20L, hero.IframeUntilTicks);

            Assert.AreEqual(1, bus.CountOf<DashUsed>());
            Assert.AreEqual(1, bus.CountOf<IframesGranted>());

            var ig = bus.Of<IframesGranted>().Single();
            Assert.AreEqual("hero", ig.ActorId);
            Assert.AreEqual(20L,    ig.UntilTicks);
            Assert.AreEqual("dash", ig.SourceTag);
        }

        [Test]
        public void Dash_OnCooldown_ReturnsFalse()
        {
            var (rt, _, hero, _) = NewScene();
            Assert.IsTrue (rt.BeginDash(hero, 1f, 0f, 1f, iframeTicks: 5L, cooldownTicks: 30L));
            Assert.IsFalse(rt.BeginDash(hero, 1f, 0f, 1f, iframeTicks: 5L, cooldownTicks: 30L));
        }

        // ---------------- Parry ----------------

        [Test]
        public void Parry_ConvertsIncomingHit_Publishes_ParrySucceeded()
        {
            var (rt, bus, hero, goblin) = NewScene();
            // Goblin opens a parry window first.
            rt.BeginParry(goblin, windowTicks: 20L, cooldownTicks: 30L);

            rt.BeginAttack(hero, MeleeDef());
            rt.AdvanceTicks(5L); // Active

            Assert.AreEqual(10, goblin.Health, "parry must nullify damage");
            Assert.AreEqual(1,  bus.CountOf<ParrySucceeded>());
            Assert.AreEqual(0,  bus.CountOf<HitConfirmed>(), "no hit landed");
            Assert.AreEqual(0,  bus.CountOf<DamageDealt>());
            Assert.IsFalse(rt.IsParryActive(goblin), "parry window consumed on success");
        }

        [Test]
        public void ParryWindow_ExpiresOnTickPastEnd()
        {
            var (rt, _, _, goblin) = NewScene();
            rt.BeginParry(goblin, windowTicks: 5L, cooldownTicks: 30L);
            Assert.IsTrue(rt.IsParryActive(goblin));

            rt.AdvanceTicks(4L);
            Assert.IsTrue(rt.IsParryActive(goblin));

            rt.AdvanceTicks(2L); // crosses t=5
            Assert.IsFalse(rt.IsParryActive(goblin));
        }

        // ---------------- Lethal hit ----------------

        [Test]
        public void LethalHit_PublishesTargetDowned()
        {
            var (rt, bus, hero, goblin) = NewScene(goblinHealth: 3);
            rt.BeginAttack(hero, MeleeDef(damage: 10));
            rt.AdvanceTicks(5L);

            Assert.AreEqual(0, goblin.Health);
            Assert.AreEqual(1, bus.CountOf<TargetDowned>());

            var td = bus.Of<TargetDowned>().Single();
            Assert.AreEqual("g1",    td.TargetId);
            Assert.AreEqual("hero",  td.KillerId);
            Assert.AreEqual("slash", td.AttackId);
        }

        // ---------------- Determinism ----------------

        [Test]
        public void Identical_Scenarios_Produce_Identical_EventLogs()
        {
            // Run the same combat twice; compare event count per type.
            var (rtA, busA, heroA, _) = NewScene();
            var (rtB, busB, heroB, _) = NewScene();
            rtA.BeginAttack(heroA, MeleeDef(damage: 4));
            rtA.AdvanceTicks(20L);
            rtB.BeginAttack(heroB, MeleeDef(damage: 4));
            rtB.AdvanceTicks(20L);

            Assert.AreEqual(busA.CountOf<AttackStarted>(),  busB.CountOf<AttackStarted>());
            Assert.AreEqual(busA.CountOf<HitConfirmed>(),   busB.CountOf<HitConfirmed>());
            Assert.AreEqual(busA.CountOf<DamageDealt>(),    busB.CountOf<DamageDealt>());
            Assert.AreEqual(busA.CountOf<DamageTaken>(),    busB.CountOf<DamageTaken>());
            Assert.AreEqual(busA.CountOf<AttackEnded>(),    busB.CountOf<AttackEnded>());
        }

        // ---------------- Cancel ----------------

        [Test]
        public void CancelAttack_RemovesFromActive_AndPublishesEnded_Cancelled()
        {
            var (rt, bus, hero, _) = NewScene();
            var atk = rt.BeginAttack(hero, MeleeDef(windup: 10L));
            Assert.AreEqual(1, rt.ActiveAttacks.Count);

            Assert.IsTrue(rt.CancelAttack(atk));
            Assert.AreEqual(0, rt.ActiveAttacks.Count);

            var ended = bus.Of<AttackEnded>().Single();
            Assert.IsTrue(ended.Cancelled);
            Assert.AreEqual("slash", ended.AttackId);
        }
    }
}
