using System;
using System.IO;
using NUnit.Framework;
using ChaosWorld.Core.Save;
using ChaosWorld.Data.Save;
using ChaosWorld.Infrastructure.Save.Json;
using ChaosWorld.Infrastructure.Save.Storage;

namespace ChaosWorld.Infrastructure.Save.Tests
{
    [TestFixture]
    public sealed class SaveServiceTests
    {
        private string      _root;
        private SaveService _service;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(),
                                 "chaosworld-svc-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);

            _service = new SaveService(
                serializer: new SaveSerializer(
                    new JsonSaveWriter(prettyPrint: true),
                    new JsonSaveReader(),
                    new SaveMigration(SaveVersion.Current)),
                store: new AtomicFileStore(),
                paths: new SlotPaths(_root, ".json"),
                utcNow:   () => new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                playTime: () => TimeSpan.FromMinutes(5));
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        }

        [Test]
        public void Save_then_Load_roundtrips_state()
        {
            var state = new SaveState();
            state.player.health    = 88;
            state.weapon.equippedWeaponId = "spear";

            var save = _service.Save(0, state, SaveTrigger.Manual, label: "alpha");
            Assert.IsTrue(save.Success, save.Message);

            var load = _service.Load(0);
            Assert.IsTrue(load.Success, load.Message);
            Assert.AreEqual(88,      load.State.player.health);
            Assert.AreEqual("spear", load.State.weapon.equippedWeaponId);
            Assert.AreEqual("alpha", load.Metadata.label);
            Assert.AreEqual("Manual", load.Metadata.trigger);
        }

        [Test]
        public void Save_writes_atomic_and_keeps_backup_after_second_save()
        {
            var state = new SaveState();

            _service.Save(0, state, SaveTrigger.Manual, label: "first");
            _service.Save(0, state, SaveTrigger.Checkpoint, label: "second");

            var slotDir = Path.Combine(_root, "slot00");
            Assert.IsTrue(File.Exists(Path.Combine(slotDir, "save.json")));
            Assert.IsTrue(File.Exists(Path.Combine(slotDir, "save.json.bak")));
            Assert.IsFalse(File.Exists(Path.Combine(slotDir, "save.json.tmp")));
        }

        [Test]
        public void TryReadMetadata_returns_only_metadata_without_loading_state()
        {
            var state = new SaveState();
            state.player.health = 7;
            _service.Save(3, state, SaveTrigger.Checkpoint, label: "check");

            var ok = _service.TryReadMetadata(3, out var meta);

            Assert.IsTrue(ok);
            Assert.AreEqual(3,            meta.slot);
            Assert.AreEqual("check",      meta.label);
            Assert.AreEqual("Checkpoint", meta.trigger);
        }

        [Test]
        public void ListSlots_orders_by_slot_index()
        {
            _service.Save(2, new SaveState(), SaveTrigger.Manual);
            _service.Save(0, new SaveState(), SaveTrigger.Manual);
            _service.Save(1, new SaveState(), SaveTrigger.Manual);

            var slots = _service.ListSlots();

            Assert.AreEqual(3, slots.Count);
            Assert.AreEqual(0, slots[0].slot);
            Assert.AreEqual(1, slots[1].slot);
            Assert.AreEqual(2, slots[2].slot);
        }

        [Test]
        public void DeleteSlot_removes_all_artifacts()
        {
            _service.Save(5, new SaveState(), SaveTrigger.Manual);

            var deleted = _service.DeleteSlot(5);

            Assert.IsTrue(deleted);
            Assert.IsFalse(_service.TryReadMetadata(5, out _));
            Assert.AreEqual(0, _service.ListSlots().Count);
        }

        [Test]
        public void Load_falls_back_to_backup_when_primary_is_missing()
        {
            _service.Save(1, new SaveState { player = new PlayerState { health = 11 } }, SaveTrigger.Manual);
            _service.Save(1, new SaveState { player = new PlayerState { health = 22 } }, SaveTrigger.Manual);

            File.Delete(Path.Combine(_root, "slot01", "save.json"));

            var load = _service.Load(1);

            Assert.IsTrue(load.Success, load.Message);
            Assert.AreEqual(11, load.State.player.health);
        }

        [Test]
        public void Save_rejects_negative_slot()
        {
            var outcome = _service.Save(-1, new SaveState(), SaveTrigger.Manual);
            Assert.IsFalse(outcome.Success);
        }

        [Test]
        public void Load_returns_failure_when_slot_missing()
        {
            var load = _service.Load(42);
            Assert.IsFalse(load.Success);
        }
    }
}
