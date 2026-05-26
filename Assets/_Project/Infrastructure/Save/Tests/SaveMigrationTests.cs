using System;
using NUnit.Framework;
using ChaosWorld.Core.Save;

namespace ChaosWorld.Infrastructure.Save.Tests
{
    [TestFixture]
    public sealed class SaveMigrationTests
    {
        [Test]
        public void Migrate_is_noop_when_snapshot_already_at_target()
        {
            var migration = new SaveMigration(new SaveVersion(1));
            var snap = new SaveSnapshot(1, new SaveMetadata { schemaVersion = 1 },
                                        new ChaosWorld.Data.Save.SaveState());

            Assert.DoesNotThrow(() => migration.Migrate(snap));
            Assert.AreEqual(1, snap.schemaVersion);
            Assert.AreEqual(1, snap.metadata.schemaVersion);
        }

        [Test]
        public void Migrate_throws_when_no_step_exists_for_current_version()
        {
            var migration = new SaveMigration(new SaveVersion(3));
            var snap = new SaveSnapshot(1, new SaveMetadata { schemaVersion = 1 },
                                        new ChaosWorld.Data.Save.SaveState());

            Assert.Throws<InvalidOperationException>(() => migration.Migrate(snap));
        }

        [Test]
        public void Migrate_applies_chain_in_order_and_bumps_versions()
        {
            var migration = new SaveMigration(new SaveVersion(3))
                .AddStep(new RecordingStep(new SaveVersion(1), new SaveVersion(2), "v1->v2"))
                .AddStep(new RecordingStep(new SaveVersion(2), new SaveVersion(3), "v2->v3"));

            var snap = new SaveSnapshot(1,
                new SaveMetadata { schemaVersion = 1 },
                new ChaosWorld.Data.Save.SaveState());

            migration.Migrate(snap);

            Assert.AreEqual(3, snap.schemaVersion);
            Assert.AreEqual(3, snap.metadata.schemaVersion);
            Assert.AreEqual("v1->v2|v2->v3", snap.metadata.label);
        }

        private sealed class RecordingStep : ISaveMigrationStep
        {
            public SaveVersion FromVersion { get; }
            public SaveVersion ToVersion   { get; }
            private readonly string _tag;

            public RecordingStep(SaveVersion from, SaveVersion to, string tag)
            {
                FromVersion = from;
                ToVersion   = to;
                _tag        = tag;
            }

            public void Apply(SaveSnapshot snapshot)
            {
                if (snapshot.metadata.label == null) snapshot.metadata.label = string.Empty;
                snapshot.metadata.label = snapshot.metadata.label.Length == 0
                    ? _tag
                    : snapshot.metadata.label + "|" + _tag;
            }
        }
    }
}
