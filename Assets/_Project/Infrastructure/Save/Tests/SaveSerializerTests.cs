using System.IO;
using NUnit.Framework;
using ChaosWorld.Core.Save;
using ChaosWorld.Data.Save;
using ChaosWorld.Infrastructure.Save.Json;

namespace ChaosWorld.Infrastructure.Save.Tests
{
    [TestFixture]
    public sealed class SaveSerializerTests
    {
        private static SaveSerializer NewSerializer()
        {
            return new SaveSerializer(
                writer:    new JsonSaveWriter(prettyPrint: true),
                reader:    new JsonSaveReader(),
                migration: new SaveMigration(SaveVersion.Current));
        }

        [Test]
        public void Roundtrip_preserves_state_and_metadata()
        {
            var serializer = NewSerializer();
            var metadata = new SaveMetadata(
                slot:          0,
                schemaVersion: SaveVersion.Current,
                label:         "smoke",
                trigger:       SaveTrigger.Manual,
                createdAtUtc:  new System.DateTime(2024, 1, 2, 3, 4, 5, System.DateTimeKind.Utc),
                modifiedAtUtc: new System.DateTime(2024, 1, 2, 3, 4, 5, System.DateTimeKind.Utc),
                playTime:      System.TimeSpan.FromMinutes(7));
            var state = new SaveState();
            state.player.health    = 42;
            state.player.maxHealth = 99;
            state.world.seed       = 1234;
            state.weapon.ownedWeaponIds.Add("axe");
            state.boss.defeatedBossIds.Add("warden");

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                serializer.Serialize(ms, metadata, state);
                bytes = ms.ToArray();
            }

            SaveSnapshot snap;
            using (var ms = new MemoryStream(bytes))
                snap = serializer.Deserialize(ms);

            Assert.AreEqual(SaveVersion.Current.Value, snap.schemaVersion);
            Assert.AreEqual("smoke",  snap.metadata.label);
            Assert.AreEqual("Manual", snap.metadata.trigger);
            Assert.AreEqual(42,       snap.state.player.health);
            Assert.AreEqual(1234,     snap.state.world.seed);
            CollectionAssert.AreEqual(new[] { "axe" },    snap.state.weapon.ownedWeaponIds);
            CollectionAssert.AreEqual(new[] { "warden" }, snap.state.boss.defeatedBossIds);
        }

        [Test]
        public void Serialize_is_deterministic_for_equal_input()
        {
            var serializer = NewSerializer();
            var metadata = new SaveMetadata(
                slot:          0,
                schemaVersion: SaveVersion.Current,
                label:         "det",
                trigger:       SaveTrigger.Checkpoint,
                createdAtUtc:  new System.DateTime(2024, 5, 1, 12, 0, 0, System.DateTimeKind.Utc),
                modifiedAtUtc: new System.DateTime(2024, 5, 1, 12, 0, 0, System.DateTimeKind.Utc),
                playTime:      System.TimeSpan.FromSeconds(30));
            var state = new SaveState();

            byte[] a, b;
            using (var ms = new MemoryStream()) { serializer.Serialize(ms, metadata, state); a = ms.ToArray(); }
            using (var ms = new MemoryStream()) { serializer.Serialize(ms, metadata, state); b = ms.ToArray(); }

            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void Partial_load_returns_metadata_only_without_state_allocation()
        {
            var serializer = NewSerializer();
            var metadata = new SaveMetadata(
                slot:          7,
                schemaVersion: SaveVersion.Current,
                label:         "peek",
                trigger:       SaveTrigger.ApplicationQuit,
                createdAtUtc:  System.DateTime.UtcNow,
                modifiedAtUtc: System.DateTime.UtcNow,
                playTime:      System.TimeSpan.Zero);
            var state = new SaveState();

            byte[] bytes;
            using (var ms = new MemoryStream())
            {
                serializer.Serialize(ms, metadata, state);
                bytes = ms.ToArray();
            }

            using var read = new MemoryStream(bytes);
            var peeked = serializer.DeserializeMetadata(read);

            Assert.AreEqual(7,                            peeked.slot);
            Assert.AreEqual("peek",                       peeked.label);
            Assert.AreEqual("ApplicationQuit",            peeked.trigger);
            Assert.AreEqual(SaveVersion.Current.Value,    peeked.schemaVersion);
        }

        [Test]
        public void Schema_version_peek_does_not_need_metadata_block()
        {
            var serializer = NewSerializer();
            var json = "{ \"schemaVersion\": 7, \"metadata\": null, \"state\": null }";
            using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

            var version = serializer.DeserializeSchemaVersion(ms);

            Assert.AreEqual(7, version);
        }
    }
}
