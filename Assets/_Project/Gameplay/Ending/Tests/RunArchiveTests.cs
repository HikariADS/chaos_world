using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.Ending.Tests
{
    public class RunArchiveTests
    {
        private static RunSummary ValidSummary(string title = "The Wanderer", long generatedAt = 0L)
            => new RunSummary(
                reward:           new EndingReward(title, 0, "weapon.x", RunBossEcho.Empty),
                metrics:          RunMetrics.Empty,
                worldSnapshot:    WorldSnapshot.Empty,
                generatedAtTicks: generatedAt);

        [Test]
        public void EmptyArchive_HasZeroEntries()
        {
            var a = new RunArchive();
            Assert.AreEqual(0, a.Count);
            Assert.AreEqual(0, a.Entries.Count);
        }

        [Test]
        public void IndexerOutOfRange_Throws()
        {
            var a = new RunArchive();
            Assert.Throws<ArgumentOutOfRangeException>(() => { var _ = a[-1]; });
            Assert.Throws<ArgumentOutOfRangeException>(() => { var _ = a[0];  });
        }

        // Append is internal — exercised through EndingRuntime — but the
        // append-only / no-overwrite invariants are properties of the
        // class itself worth pinning down here as well.

        [Test]
        public void Entries_ReadOnlyView_ReflectsAppendsOnly()
        {
            var rt = new EndingRuntime(new EndingResolver(), new RunArchive());
            // we'll route through the runtime so the spec contract is honoured

            var archive = new RunArchive();
            rt = new EndingRuntime(new EndingResolver(), archive);

            rt.Archive(ValidSummary("First"),  10);
            rt.Archive(ValidSummary("Second"), 20);
            rt.Archive(ValidSummary("Third"),  30);

            Assert.AreEqual(3, archive.Count);
            Assert.AreEqual("First",  archive[0].Title);
            Assert.AreEqual("Second", archive[1].Title);
            Assert.AreEqual("Third",  archive[2].Title);
        }

        [Test]
        public void Archive_RejectsUninitializedSummary()
        {
            var archive = new RunArchive();
            var rt = new EndingRuntime(new EndingResolver(), archive);
            Assert.Throws<ArgumentException>(() => rt.Archive(default, 0));
            Assert.AreEqual(0, archive.Count, "failed append must not grow the archive");
        }

        [Test]
        public void Archive_IndicesAreContiguousAndStable()
        {
            var archive = new RunArchive();
            var rt = new EndingRuntime(new EndingResolver(), archive);

            int i0 = rt.Archive(ValidSummary("A"), 1);
            int i1 = rt.Archive(ValidSummary("B"), 2);
            int i2 = rt.Archive(ValidSummary("C"), 3);

            Assert.AreEqual(0, i0);
            Assert.AreEqual(1, i1);
            Assert.AreEqual(2, i2);

            // Original entries must still be present and equal — no
            // overwrite or reorder.
            Assert.AreEqual("A", archive[0].Title);
            Assert.AreEqual("B", archive[1].Title);
            Assert.AreEqual("C", archive[2].Title);
        }
    }
}
