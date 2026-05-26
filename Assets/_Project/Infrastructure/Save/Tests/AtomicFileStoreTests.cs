using System;
using System.IO;
using NUnit.Framework;
using ChaosWorld.Infrastructure.Save.Storage;

namespace ChaosWorld.Infrastructure.Save.Tests
{
    [TestFixture]
    public sealed class AtomicFileStoreTests
    {
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(),
                                 "chaosworld-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
        }

        [Test]
        public void First_write_creates_target_without_backup()
        {
            var store  = new AtomicFileStore();
            var target = Path.Combine(_root, "f.bin");
            var tmp    = target + ".tmp";
            var bak    = target + ".bak";

            store.WriteAtomic(target, tmp, bak, s =>
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes("v1");
                s.Write(bytes, 0, bytes.Length);
            });

            Assert.IsTrue(File.Exists(target));
            Assert.IsFalse(File.Exists(bak));
            Assert.IsFalse(File.Exists(tmp));
            Assert.AreEqual("v1", File.ReadAllText(target));
        }

        [Test]
        public void Second_write_rotates_old_target_into_backup()
        {
            var store  = new AtomicFileStore();
            var target = Path.Combine(_root, "f.bin");
            var tmp    = target + ".tmp";
            var bak    = target + ".bak";

            store.WriteAtomic(target, tmp, bak, s => s.Write(new byte[] { 1 }, 0, 1));
            store.WriteAtomic(target, tmp, bak, s => s.Write(new byte[] { 2 }, 0, 1));

            Assert.IsTrue(File.Exists(target));
            Assert.IsTrue(File.Exists(bak));
            Assert.IsFalse(File.Exists(tmp));
            Assert.AreEqual(new byte[] { 2 }, File.ReadAllBytes(target));
            Assert.AreEqual(new byte[] { 1 }, File.ReadAllBytes(bak));
        }

        [Test]
        public void TryRestoreFromBackup_replaces_missing_primary()
        {
            var store  = new AtomicFileStore();
            var target = Path.Combine(_root, "f.bin");
            var bak    = target + ".bak";
            File.WriteAllText(bak, "backup-payload");

            var restored = store.TryRestoreFromBackup(target, bak);

            Assert.IsTrue(restored);
            Assert.AreEqual("backup-payload", File.ReadAllText(target));
        }

        [Test]
        public void DeleteSlotFiles_removes_all_artifacts_and_empty_folder()
        {
            var store    = new AtomicFileStore();
            var slotDir  = Path.Combine(_root, "slot00");
            Directory.CreateDirectory(slotDir);
            var target   = Path.Combine(slotDir, "save.json");
            var tmp      = target + ".tmp";
            var bak      = target + ".bak";
            File.WriteAllText(target, "a");
            File.WriteAllText(bak,    "b");
            File.WriteAllText(tmp,    "c");

            store.DeleteSlotFiles(target, tmp, bak);

            Assert.IsFalse(File.Exists(target));
            Assert.IsFalse(File.Exists(tmp));
            Assert.IsFalse(File.Exists(bak));
            Assert.IsFalse(Directory.Exists(slotDir));
        }
    }
}
