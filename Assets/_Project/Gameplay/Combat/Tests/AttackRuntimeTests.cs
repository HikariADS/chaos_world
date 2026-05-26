using System;
using NUnit.Framework;
using ChaosWorld.Gameplay.Combat;

namespace ChaosWorld.Gameplay.Combat.Tests
{
    public sealed class AttackRuntimeTests
    {
        private static AttackDefinition Def(
            long w = 10L, long a = 5L, long r = 5L, long cd = 30L,
            int  damage = 4) =>
            new AttackDefinition(
                id:            "slash",
                baseDamage:    damage,
                windupTicks:   w,
                activeTicks:   a,
                recoveryTicks: r,
                cooldownTicks: cd,
                hitbox:        HitboxShape.ForwardLine,
                range:         2f);

        [Test]
        public void Definition_TotalTicks_IsSumOfPhases()
        {
            var d = Def(w: 10L, a: 5L, r: 5L);
            Assert.AreEqual(20L, d.TotalTicks);
        }

        [Test]
        public void Definition_InvalidActiveTicks_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AttackDefinition("x", 1, 1L, 0L, 1L, 1L, HitboxShape.Radius, 1f));
        }

        [Test]
        public void Phases_TransitionAtBoundaries()
        {
            var attacker = new TestEntity("hero", Faction.Player);
            var atk = new AttackRuntime(attacker, Def(w: 10L, a: 5L, r: 5L), startedAtTicks: 0L);

            Assert.AreEqual(AttackPhase.Windup, atk.Phase);

            atk.AdvanceTicks(9L);  Assert.AreEqual(AttackPhase.Windup,   atk.Phase, "still in windup at t=9");
            atk.AdvanceTicks(1L);  Assert.AreEqual(AttackPhase.Active,   atk.Phase, "active at t=10");
            atk.AdvanceTicks(4L);  Assert.AreEqual(AttackPhase.Active,   atk.Phase, "still active at t=14");
            atk.AdvanceTicks(1L);  Assert.AreEqual(AttackPhase.Recovery, atk.Phase, "recovery at t=15");
            atk.AdvanceTicks(4L);  Assert.AreEqual(AttackPhase.Recovery, atk.Phase, "still recovery at t=19");
            atk.AdvanceTicks(1L);  Assert.AreEqual(AttackPhase.Done,     atk.Phase, "done at t=20");
        }

        [Test]
        public void ZeroWindup_StartsActive()
        {
            var attacker = new TestEntity("hero", Faction.Player);
            var atk = new AttackRuntime(attacker, Def(w: 0L, a: 3L, r: 3L), startedAtTicks: 0L);
            Assert.AreEqual(AttackPhase.Active, atk.Phase);
        }

        [Test]
        public void AdvanceTicks_OnDone_IsNoOp()
        {
            var attacker = new TestEntity("hero", Faction.Player);
            var atk = new AttackRuntime(attacker, Def(w: 1L, a: 1L, r: 1L), startedAtTicks: 0L);
            atk.AdvanceTicks(100L);
            Assert.AreEqual(AttackPhase.Done, atk.Phase);
            var beforeElapsed = atk.ElapsedTicks;
            atk.AdvanceTicks(50L);
            Assert.AreEqual(AttackPhase.Done, atk.Phase);
            Assert.AreEqual(beforeElapsed, atk.ElapsedTicks, "AdvanceTicks must be a no-op once Done");
        }

        [Test]
        public void AdvanceTicks_NegativeDelta_Throws()
        {
            var atk = new AttackRuntime(new TestEntity("x"), Def(), startedAtTicks: 0L);
            Assert.Throws<ArgumentOutOfRangeException>(() => atk.AdvanceTicks(-1L));
        }

        [Test]
        public void ResolvedTargets_StartsEmpty()
        {
            var atk = new AttackRuntime(new TestEntity("x"), Def(), startedAtTicks: 0L);
            Assert.AreEqual(0, atk.ResolvedTargets.Count);
            Assert.IsFalse(atk.HasResolvedTarget("anyone"));
        }

        [Test]
        public void MarkTargetResolved_AddsToSet_DuplicatesReturnFalse()
        {
            var atk = new AttackRuntime(new TestEntity("x"), Def(), startedAtTicks: 0L);

            Assert.IsTrue (atk.MarkTargetResolved("g1"), "first add returns true");
            Assert.IsFalse(atk.MarkTargetResolved("g1"), "duplicate add returns false");
            Assert.IsTrue (atk.MarkTargetResolved("g2"), "different target returns true");

            Assert.IsTrue (atk.HasResolvedTarget("g1"));
            Assert.IsTrue (atk.HasResolvedTarget("g2"));
            Assert.IsFalse(atk.HasResolvedTarget("g3"));
            Assert.AreEqual(2, atk.ResolvedTargets.Count);
        }

        [Test]
        public void MarkTargetResolved_Null_Throws()
        {
            var atk = new AttackRuntime(new TestEntity("x"), Def(), startedAtTicks: 0L);
            Assert.Throws<System.ArgumentNullException>(() => atk.MarkTargetResolved(null));
        }

        [Test]
        public void Cancel_MovesToDone()
        {
            var atk = new AttackRuntime(new TestEntity("x"), Def(), startedAtTicks: 0L);
            atk.Cancel();
            Assert.AreEqual(AttackPhase.Done, atk.Phase);
        }

        // ---------------- AttackSequence ----------------

        [Test]
        public void Sequence_Advance_WalksSteps_ThenFinishes()
        {
            var a = Def(damage: 1);
            var b = Def(damage: 2);
            var c = Def(damage: 3);
            var seq = new AttackSequence(new[] { a, b, c }, chainWindowTicks: 5L);

            Assert.AreEqual(0, seq.CurrentIndex);
            Assert.AreEqual(1, seq.Current.BaseDamage);

            Assert.IsTrue (seq.Advance());
            Assert.AreEqual(2, seq.Current.BaseDamage);

            Assert.IsTrue (seq.Advance());
            Assert.AreEqual(3, seq.Current.BaseDamage);

            Assert.IsFalse(seq.Advance(), "no next step after last");
            Assert.IsTrue (seq.IsFinished);
        }

        [Test]
        public void Sequence_Reset_RewindsToFirst()
        {
            var seq = new AttackSequence(new[] { Def(), Def(), Def() }, chainWindowTicks: 5L);
            seq.Advance();
            seq.Advance();
            seq.Reset();
            Assert.AreEqual(0, seq.CurrentIndex);
        }

        [Test]
        public void Sequence_EmptySteps_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new AttackSequence(Array.Empty<AttackDefinition>(), 1L));
        }

        [Test]
        public void Sequence_NegativeChainWindow_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new AttackSequence(new[] { Def() }, chainWindowTicks: -1L));
        }
    }
}
