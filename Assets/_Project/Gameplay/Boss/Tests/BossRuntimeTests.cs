using System;
using System.Linq;
using ChaosWorld.Core.Events.Domain;
using ChaosWorld.Gameplay.Boss.Events;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Boss.Tests
{
    [TestFixture]
    public sealed class BossRuntimeTests
    {
        // ---------- Ctor / lookup -------------------------------------------

        [Test]
        public void Ctor_NullBus_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new BossRuntime(null));
        }

        [Test]
        public void GetEncounter_NotActive_ReturnsNull()
        {
            var rt = new BossRuntime(new RecordingBus());
            Assert.IsNull(rt.GetEncounter(new TestTarget("hero")));
        }

        // ---------- StartEncounter ------------------------------------------

        [Test]
        public void StartEncounter_NullArgs_Throw()
        {
            var rt   = new BossRuntime(new RecordingBus());
            var boss = new TestBoss(Defs.ThreePhaseBoss());
            var hero = new TestTarget("hero");

            Assert.Throws<ArgumentNullException>(() => rt.StartEncounter(null, hero, in BossMemory.Empty, 0L));
            Assert.Throws<ArgumentNullException>(() => rt.StartEncounter(boss, null, in BossMemory.Empty, 0L));
        }

        [Test]
        public void StartEncounter_EmptyTargetId_Throws()
        {
            var rt   = new BossRuntime(new RecordingBus());
            var boss = new TestBoss(Defs.ThreePhaseBoss());
            Assert.Throws<ArgumentException>(() =>
                rt.StartEncounter(boss, new TestTarget(""), in BossMemory.Empty, 0L));
        }

        [Test]
        public void StartEncounter_RegistersEncounter_PublishesStartedEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new BossRuntime(bus);
            var boss = new TestBoss(Defs.ThreePhaseBoss("scripted"));
            var hero = new TestTarget("hero");

            var e = rt.StartEncounter(boss, hero, in BossMemory.Empty, timestampTicks: 10L);

            Assert.IsNotNull(e);
            Assert.AreSame(e, rt.GetEncounter(hero));
            Assert.AreEqual(0,        e.CurrentPhaseIndex);
            Assert.AreEqual("P1",     e.CurrentPhase.Id);
            Assert.AreEqual("B1",     e.CurrentBehavior.Id);
            Assert.AreEqual(10L,      e.StartedAtTicks);
            Assert.IsFalse(e.IsCompleted);

            Assert.AreEqual(1, bus.CountOf<BossEncounterStarted>());
            var ev = bus.Of<BossEncounterStarted>().Single();
            Assert.AreEqual("scripted", ev.BossId);
            Assert.AreEqual("hero",     ev.TargetId);
            Assert.AreEqual(3,          ev.TotalPhases);
            Assert.AreEqual("P1",       ev.OpeningPhaseId);
            Assert.AreEqual("B1",       ev.OpeningBehaviorId);
            Assert.AreEqual(10L,        ev.TimestampTicks);
        }

        [Test]
        public void StartEncounter_OverExisting_ReplacesWithoutCompletionEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new BossRuntime(bus);
            var boss = new TestBoss(Defs.ThreePhaseBoss("scripted"));
            var hero = new TestTarget("hero");

            var first  = rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);
            var second = rt.StartEncounter(boss, hero, in BossMemory.Empty, 5L);

            Assert.AreNotSame(first, second);
            Assert.AreEqual(2, bus.CountOf<BossEncounterStarted>());
            Assert.AreEqual(0, bus.CountOf<BossEncounterCompleted>(), "hard-reset does not fake a completion");
            Assert.AreEqual(0, bus.CountOf<BossDefeated>());
        }

        // ---------- AdvancePhase --------------------------------------------

        [Test]
        public void AdvancePhase_NoActiveEncounter_ReturnsFalse_NoEvent()
        {
            var bus = new RecordingBus();
            var rt  = new BossRuntime(bus);
            Assert.IsFalse(rt.AdvancePhase(new TestTarget("ghost"), 0L));
            Assert.AreEqual(0, bus.CountOf<BossPhaseAdvanced>());
        }

        [Test]
        public void AdvancePhase_HappyPath_AdvancesAndPublishesEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new BossRuntime(bus);
            var boss = new TestBoss(Defs.ThreePhaseBoss("scripted"));
            var hero = new TestTarget("hero");
            var e    = rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);

            Assert.IsTrue(rt.AdvancePhase(hero, 100L));
            Assert.AreEqual(1,    e.CurrentPhaseIndex);
            Assert.AreEqual("P2", e.CurrentPhase.Id);
            Assert.AreEqual("B2", e.CurrentBehavior.Id);

            Assert.AreEqual(1, bus.CountOf<BossPhaseAdvanced>());
            var ev = bus.Of<BossPhaseAdvanced>().Single();
            Assert.AreEqual("P1", ev.PreviousPhaseId);
            Assert.AreEqual("P2", ev.CurrentPhaseId);
            Assert.AreEqual("B2", ev.CurrentBehaviorId);
            Assert.AreEqual(0,    ev.PreviousPhaseIndex);
            Assert.AreEqual(1,    ev.CurrentPhaseIndex);
            Assert.AreEqual(100L, ev.TimestampTicks);
        }

        [Test]
        public void AdvancePhase_AtFinalPhase_ReturnsFalse_NoEvent()
        {
            var bus  = new RecordingBus();
            var rt   = new BossRuntime(bus);
            var boss = new TestBoss(Defs.ThreePhaseBoss());
            var hero = new TestTarget("hero");
            rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);

            Assert.IsTrue (rt.AdvancePhase(hero, 1L)); // → P2
            Assert.IsTrue (rt.AdvancePhase(hero, 2L)); // → P3
            Assert.IsFalse(rt.AdvancePhase(hero, 3L), "already final");

            Assert.AreEqual(2, bus.CountOf<BossPhaseAdvanced>(),
                "no event for the no-op advance past the final phase");
        }

        [Test]
        public void AdvancePhase_AfterComplete_ReturnsFalse()
        {
            var bus  = new RecordingBus();
            var rt   = new BossRuntime(bus);
            var boss = new TestBoss(Defs.ThreePhaseBoss());
            var hero = new TestTarget("hero");
            rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);
            rt.Complete(hero, 50L);

            Assert.IsFalse(rt.AdvancePhase(hero, 60L),
                "Complete removes the encounter; subsequent AdvancePhase is a silent false");
        }

        // ---------- Complete ------------------------------------------------

        [Test]
        public void Complete_NoActiveEncounter_ReturnsNull_NoEvents()
        {
            var bus = new RecordingBus();
            var rt  = new BossRuntime(bus);
            Assert.IsNull(rt.Complete(new TestTarget("ghost"), 0L));
            Assert.AreEqual(0, bus.CountOf<BossEncounterCompleted>());
            Assert.AreEqual(0, bus.CountOf<BossDefeated>());
        }

        [Test]
        public void Complete_HappyPath_RemovesEncounter_PublishesCompletedAndDefeated()
        {
            var bus    = new RecordingBus();
            var rt     = new BossRuntime(bus);
            var boss   = new TestBoss(Defs.ThreePhaseBoss("scripted"));
            var hero   = new TestTarget("hero");
            var memory = new BossMemory(damageDealt: 100, parries: 5);

            rt.StartEncounter(boss, hero, in memory, timestampTicks: 0L);
            var reward = rt.Complete(hero, timestampTicks: 80L);

            Assert.IsTrue(reward.HasValue);
            Assert.AreEqual("scripted", reward.Value.BossId);
            Assert.AreEqual(BossResolver.ProfileBerserker, reward.Value.WeaponProfileId,
                "DamageDealt is the dominant counter → berserker profile");
            Assert.IsNull(rt.GetEncounter(hero), "encounter is removed on completion");

            // BossEncounterCompleted carries the same fields as the returned reward.
            Assert.AreEqual(1, bus.CountOf<BossEncounterCompleted>());
            var completed = bus.Of<BossEncounterCompleted>().Single();
            Assert.AreEqual("scripted",                       completed.BossId);
            Assert.AreEqual("hero",                           completed.TargetId);
            Assert.AreEqual(BossResolver.ProfileBerserker,    completed.WeaponProfileId);
            Assert.AreEqual(reward.Value.Score,               completed.Score);
            Assert.AreEqual(80L - 0L,                         completed.DurationTicks);
            Assert.AreEqual(80L,                              completed.TimestampTicks);

            // Cross-cutting Core event is published in parallel.
            Assert.AreEqual(1, bus.CountOf<BossDefeated>());
            var defeated = bus.Of<BossDefeated>().Single();
            Assert.AreEqual("scripted",          defeated.BossId);
            Assert.AreEqual(80L,                 defeated.DurationTicks);
            Assert.AreEqual(memory.DamageTaken,  defeated.DamageTaken);
            Assert.AreEqual(0,                   defeated.DeathCount);
        }

        [Test]
        public void Complete_Twice_SecondCallIsSilent()
        {
            var bus  = new RecordingBus();
            var rt   = new BossRuntime(bus);
            var boss = new TestBoss(Defs.ThreePhaseBoss());
            var hero = new TestTarget("hero");
            rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);

            Assert.IsTrue (rt.Complete(hero, 10L).HasValue);
            Assert.IsFalse(rt.Complete(hero, 20L).HasValue, "second call is a no-op");
            Assert.AreEqual(1, bus.CountOf<BossEncounterCompleted>());
            Assert.AreEqual(1, bus.CountOf<BossDefeated>());
        }

        // ---------- Encounter effective stats -------------------------------

        [Test]
        public void Encounter_EffectiveStats_ScaleWithPhase()
        {
            var rt   = new BossRuntime(new RecordingBus());
            var boss = new TestBoss(Defs.ThreePhaseBoss());
            var hero = new TestTarget("hero");
            var e    = rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);

            // Phase P1: B1.BaseDamage=10, multipliers=100/100.
            Assert.AreEqual(10,  e.EffectiveDamage);
            Assert.AreEqual(60L, e.EffectiveCooldownTicks);

            // Phase P2: B2.BaseDamage=20, multipliers=120/90.
            //   dmg = 20*120/100 = 24
            //   cd  = 50*90 /100 = 45
            rt.AdvancePhase(hero, 1L);
            Assert.AreEqual(24,  e.EffectiveDamage);
            Assert.AreEqual(45L, e.EffectiveCooldownTicks);

            // Phase P3: B3.BaseDamage=30, multipliers=150/80.
            //   dmg = 30*150/100 = 45
            //   cd  = 40*80 /100 = 32
            rt.AdvancePhase(hero, 2L);
            Assert.AreEqual(45,  e.EffectiveDamage);
            Assert.AreEqual(32L, e.EffectiveCooldownTicks);
        }

        // ---------- Snapshot ------------------------------------------------

        [Test]
        public void Snapshot_MirrorsEncounterState()
        {
            var rt   = new BossRuntime(new RecordingBus());
            var boss = new TestBoss(Defs.ThreePhaseBoss("scripted"));
            var hero = new TestTarget("hero");
            var e    = rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);

            rt.AdvancePhase(hero, 5L);
            var snap = e.Snapshot(7L);

            Assert.AreEqual("scripted", snap.BossId);
            Assert.AreEqual("hero",     snap.TargetId);
            Assert.AreEqual(1,          snap.CurrentPhaseIndex);
            Assert.AreEqual(3,          snap.TotalPhases);
            Assert.AreEqual("P2",       snap.CurrentPhaseId);
            Assert.AreEqual("B2",       snap.CurrentBehaviorId);
            Assert.AreEqual(24,         snap.EffectiveDamage);
            Assert.AreEqual(45L,        snap.EffectiveCooldownTicks);
            Assert.AreEqual(0L,         snap.StartedAtTicks);
            Assert.AreEqual(7L,         snap.TimestampTicks);
            Assert.IsFalse(snap.IsCompleted);
        }

        // ---------- GenerateEchoBoss forwarder ------------------------------

        [Test]
        public void GenerateEchoBoss_ForwardsToResolver_SameOutput()
        {
            var rt = new BossRuntime(new RecordingBus());
            var m  = new BossMemory(damageDealt: 500, parries: 100);

            var fromRuntime  = rt.GenerateEchoBoss("final", in m);
            var fromResolver = rt.Resolver.GenerateEchoBoss("final", in m);

            Assert.AreEqual(fromResolver, fromRuntime,
                "runtime forwarder must return the same BossEcho as the resolver");
        }

        // ---------- Full happy-path lifecycle -------------------------------

        [Test]
        public void Lifecycle_Start_Advance_Advance_Complete_PublishesEventsInOrder()
        {
            var bus  = new RecordingBus();
            var rt   = new BossRuntime(bus);
            var boss = new TestBoss(Defs.ThreePhaseBoss("scripted"));
            var hero = new TestTarget("hero");

            rt.StartEncounter(boss, hero, in BossMemory.Empty, 0L);
            rt.AdvancePhase(hero, 10L);
            rt.AdvancePhase(hero, 20L);
            rt.Complete(hero, 50L);

            Assert.AreEqual(1, bus.CountOf<BossEncounterStarted>());
            Assert.AreEqual(2, bus.CountOf<BossPhaseAdvanced>());
            Assert.AreEqual(1, bus.CountOf<BossEncounterCompleted>());
            Assert.AreEqual(1, bus.CountOf<BossDefeated>());

            // Event ordering: Started, Advanced, Advanced, Completed, Defeated.
            Assert.IsInstanceOf<BossEncounterStarted>  (bus.Log[0]);
            Assert.IsInstanceOf<BossPhaseAdvanced>     (bus.Log[1]);
            Assert.IsInstanceOf<BossPhaseAdvanced>     (bus.Log[2]);
            Assert.IsInstanceOf<BossEncounterCompleted>(bus.Log[3]);
            Assert.IsInstanceOf<BossDefeated>          (bus.Log[4]);
        }
    }
}
