using System;
using System.Linq;
using NUnit.Framework;
using ChaosWorld.Data.Runtime;
using ChaosWorld.Gameplay.Ending.Events;

namespace ChaosWorld.Gameplay.Ending.Tests
{
    public class EndingRuntimeTests
    {
        private RecordingBus  _bus;
        private RunArchive    _archive;
        private EndingRuntime _runtime;
        private TestTarget    _player;
        private TestSource    _source;

        [SetUp]
        public void Setup()
        {
            _bus     = new RecordingBus();
            _archive = new RunArchive();
            _runtime = new EndingRuntime(new EndingResolver(), _archive, _bus);
            _player  = new TestTarget("player");
            _source  = new TestSource
            {
                Telemetry      = new TelemetryState(50, 5, 20, 1, 4),
                Ecology        = new WorldEcologyState(20, 10, 0, 3),
                BossesDefeated = 1,
                TimeTicks      = 1000,
                World          = new WorldDelta(1, 1000, 2),
                BossEcho       = new RunBossEcho("e.1", RunBossAdaptation.Neutral, "default"),
            };
        }

        // ----- Construction -----

        [Test]
        public void Ctor_RejectsNullResolverOrArchive()
        {
            Assert.Throws<ArgumentNullException>(() => new EndingRuntime(null, new RunArchive(), _bus));
            Assert.Throws<ArgumentNullException>(() => new EndingRuntime(new EndingResolver(), null, _bus));
        }

        [Test]
        public void Ctor_AllowsNullBus()
        {
            var rt = new EndingRuntime(new EndingResolver(), new RunArchive());
            Assert.IsFalse(rt.CurrentPortal.IsSpawned);
            Assert.IsFalse(rt.IsRunLocked);
            Assert.AreEqual(0, rt.ArchivedCount);
        }

        // ----- SpawnPortal: spawn once / persist until used -----

        [Test]
        public void SpawnPortal_FirstCall_Spawns_AndPublishesEvent()
        {
            EndingPortal p = _runtime.SpawnPortal(Fixtures.Condition(ticks: 100), 100);

            Assert.IsTrue(p.IsSpawned);
            Assert.IsFalse(p.Entered);
            Assert.AreEqual("ending.portal", p.PortalId);
            Assert.AreEqual(100L, p.SpawnedAtTicks);
            Assert.AreEqual(1, _bus.CountOf<PortalSpawned>());

            var ev = _bus.Log.OfType<PortalSpawned>().Single();
            Assert.AreEqual("ending.portal", ev.PortalId);
            Assert.AreEqual(100L, ev.SpawnedAtTicks);
            Assert.AreEqual("boss.final", ev.Condition.FinalBossId);
        }

        [Test]
        public void SpawnPortal_RepeatedCall_NoOp_PersistsExisting()
        {
            EndingPortal first  = _runtime.SpawnPortal(Fixtures.Condition(ticks: 100), 100);
            EndingPortal second = _runtime.SpawnPortal(Fixtures.Condition(ticks: 200), 200);

            // Same portal, no second event.
            Assert.AreEqual(first.PortalId,       second.PortalId);
            Assert.AreEqual(first.SpawnedAtTicks, second.SpawnedAtTicks);
            Assert.AreEqual(1, _bus.CountOf<PortalSpawned>(), "spec: spawn once");
        }

        [Test]
        public void SpawnPortal_AfterRunLocked_IsNoOp()
        {
            _runtime.SpawnPortal(Fixtures.Condition(), 100);
            _runtime.Interact(_player, 200);
            Assert.IsTrue(_runtime.IsRunLocked);

            int before = _bus.CountOf<PortalSpawned>();
            _runtime.SpawnPortal(Fixtures.Condition(ticks: 300), 300);
            Assert.AreEqual(before, _bus.CountOf<PortalSpawned>(), "no spawn after lock");
        }

        // ----- Interact: first call wins, repeats ignored -----

        [Test]
        public void Interact_NoPortal_ReturnsFalseAndNoLock()
        {
            Assert.IsFalse(_runtime.Interact(_player, 1));
            Assert.IsFalse(_runtime.IsRunLocked);
            Assert.AreEqual(0, _bus.CountOf<PortalEntered>());
        }

        [Test]
        public void Interact_FirstCall_LocksRunAndPublishesEvent()
        {
            _runtime.SpawnPortal(Fixtures.Condition(), 100);
            bool ok = _runtime.Interact(_player, 200);

            Assert.IsTrue(ok);
            Assert.IsTrue(_runtime.IsRunLocked);
            Assert.IsTrue(_runtime.CurrentPortal.Entered);
            Assert.AreEqual("player", _runtime.CurrentPortal.EnteredByTargetId);
            Assert.AreEqual(200L,     _runtime.CurrentPortal.EnteredAtTicks);
            Assert.AreEqual(1, _bus.CountOf<PortalEntered>());
        }

        [Test]
        public void Interact_RepeatedCall_NoOp()
        {
            _runtime.SpawnPortal(Fixtures.Condition(), 100);
            _runtime.Interact(_player, 200);

            bool second = _runtime.Interact(_player, 300);
            Assert.IsFalse(second, "spec: ignore repeated interaction");
            Assert.AreEqual(200L, _runtime.CurrentPortal.EnteredAtTicks, "first-interaction tick wins");
            Assert.AreEqual(1, _bus.CountOf<PortalEntered>());
        }

        [Test]
        public void Interact_DifferentTargetAfterFirst_IsIgnored()
        {
            _runtime.SpawnPortal(Fixtures.Condition(), 100);
            _runtime.Interact(_player, 200);

            var other = new TestTarget("other");
            Assert.IsFalse(_runtime.Interact(other, 300));
            Assert.AreEqual("player", _runtime.CurrentPortal.EnteredByTargetId);
        }

        [Test]
        public void Interact_NullOrEmptyTargetId_Throws()
        {
            _runtime.SpawnPortal(Fixtures.Condition(), 100);
            Assert.Throws<ArgumentNullException>(() => _runtime.Interact(null, 200));
            Assert.Throws<ArgumentException>    (() => _runtime.Interact(new TestTarget(""), 200));
        }

        // ----- GenerateSummary -----

        [Test]
        public void GenerateSummary_RunsResolver_AndPublishesEvent()
        {
            RunSummary s = _runtime.GenerateSummary(_source, 9999);

            Assert.AreEqual(_source.Telemetry.DamageDealt, s.Metrics.DamageDealt);
            Assert.AreEqual(_source.Ecology.KillCount,     s.Metrics.MonsterKilled);
            Assert.AreEqual(9999L, s.GeneratedAtTicks);
            Assert.AreEqual(1, _bus.CountOf<RunCompleted>());

            var ev = _bus.Log.OfType<RunCompleted>().Single();
            Assert.AreEqual(s, ev.Summary);
        }

        [Test]
        public void GenerateSummary_NullSource_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => _runtime.GenerateSummary(null, 0));
        }

        [Test]
        public void GenerateSummary_DoesNotRequirePortalOrLock()
        {
            // Run is not locked, no portal spawned. Resolver-only call must still work.
            RunSummary s = _runtime.GenerateSummary(_source, 1);
            Assert.AreEqual(_source.WeaponProfileId, s.WeaponProfileId);
        }

        // ----- Archive -----

        [Test]
        public void Archive_AppendsAndPublishesEvent()
        {
            RunSummary s = _runtime.GenerateSummary(_source, 100);
            int idx = _runtime.Archive(s, 200);

            Assert.AreEqual(0, idx, "first index is 0");
            Assert.AreEqual(1, _archive.Count);
            Assert.AreEqual(s, _archive[0]);
            Assert.AreEqual(1, _bus.CountOf<ArchiveCreated>());
        }

        [Test]
        public void Archive_AppendOnly_NoOverwrite()
        {
            RunSummary s1 = _runtime.GenerateSummary(_source, 100);
            int i1 = _runtime.Archive(s1, 200);

            _source.TimeTicks = 5000;
            _source.BossesDefeated = 5;
            RunSummary s2 = _runtime.GenerateSummary(_source, 300);
            int i2 = _runtime.Archive(s2, 400);

            Assert.AreEqual(0, i1);
            Assert.AreEqual(1, i2);
            Assert.AreEqual(2, _archive.Count);
            Assert.AreEqual(s1, _archive[0], "first entry must not be overwritten");
            Assert.AreEqual(s2, _archive[1]);
            Assert.AreEqual(2, _bus.CountOf<ArchiveCreated>());
        }

        [Test]
        public void Archive_UninitializedSummary_Throws()
        {
            Assert.Throws<ArgumentException>(() => _runtime.Archive(default, 0));
        }

        // ----- Snapshot -----

        [Test]
        public void Snapshot_TracksPortal_LockAndCount()
        {
            var s0 = _runtime.Snapshot(0);
            Assert.IsFalse(s0.PortalSpawned);
            Assert.IsFalse(s0.PortalEntered);
            Assert.IsFalse(s0.RunLocked);
            Assert.AreEqual(0, s0.ArchivedCount);

            _runtime.SpawnPortal(Fixtures.Condition(), 100);
            var s1 = _runtime.Snapshot(110);
            Assert.IsTrue(s1.PortalSpawned);
            Assert.IsFalse(s1.PortalEntered);
            Assert.IsFalse(s1.RunLocked);

            _runtime.Interact(_player, 200);
            var s2 = _runtime.Snapshot(210);
            Assert.IsTrue(s2.PortalEntered);
            Assert.IsTrue(s2.RunLocked);

            _runtime.Archive(_runtime.GenerateSummary(_source, 300), 301);
            var s3 = _runtime.Snapshot(310);
            Assert.AreEqual(1, s3.ArchivedCount);
        }

        // ----- End-to-end ending flow -----

        [Test]
        public void EndingFlow_FullSequence_PublishesAllFourEventsInOrder()
        {
            _runtime.SpawnPortal(Fixtures.Condition(ticks: 100), 100);
            Assert.IsTrue(_runtime.Interact(_player, 200));
            var summary = _runtime.GenerateSummary(_source, 300);
            _runtime.Archive(summary, 400);

            var types = _bus.Log.Select(e => e.GetType()).ToList();
            int iSpawn   = types.IndexOf(typeof(PortalSpawned));
            int iEnter   = types.IndexOf(typeof(PortalEntered));
            int iDone    = types.IndexOf(typeof(RunCompleted));
            int iArchive = types.IndexOf(typeof(ArchiveCreated));

            Assert.Less(iSpawn,  iEnter);
            Assert.Less(iEnter,  iDone);
            Assert.Less(iDone,   iArchive);
            Assert.AreEqual(1, _bus.CountOf<PortalSpawned>());
            Assert.AreEqual(1, _bus.CountOf<PortalEntered>());
            Assert.AreEqual(1, _bus.CountOf<RunCompleted>());
            Assert.AreEqual(1, _bus.CountOf<ArchiveCreated>());
        }

        // ----- Determinism -----

        [Test]
        public void Sequence_IsDeterministic()
        {
            var bus1 = new RecordingBus(); var arch1 = new RunArchive();
            var bus2 = new RecordingBus(); var arch2 = new RunArchive();
            var rt1 = new EndingRuntime(new EndingResolver(), arch1, bus1);
            var rt2 = new EndingRuntime(new EndingResolver(), arch2, bus2);

            void Drive(EndingRuntime rt)
            {
                rt.SpawnPortal(Fixtures.Condition(ticks: 100, defeated: 3), 100);
                rt.Interact(new TestTarget("player"), 200);
                rt.Archive(rt.GenerateSummary(_source, 300), 400);
            }
            Drive(rt1);
            Drive(rt2);

            Assert.AreEqual(arch1.Count, arch2.Count);
            Assert.AreEqual(arch1[0],    arch2[0]);
            Assert.AreEqual(rt1.Snapshot(500), rt2.Snapshot(500));
        }
    }
}
