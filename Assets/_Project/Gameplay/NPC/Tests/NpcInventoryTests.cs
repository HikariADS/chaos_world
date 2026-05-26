using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    public class NpcInventoryTests
    {
        [Test]
        public void Empty_HasNoItems()
        {
            var inv = new NpcInventory();
            Assert.AreEqual(0, inv.DistinctItemCount);
            Assert.AreEqual(0, inv.Count("anything"));
            Assert.IsFalse(inv.Contains("anything"));
        }

        [Test]
        public void Ctor_CopiesInitialStock_AndPrunesZeros()
        {
            var initial = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "potion",   3 },
                { "key",      0 }, // pruned
                { "scroll",   1 },
            };
            var inv = new NpcInventory(initial);

            Assert.AreEqual(2, inv.DistinctItemCount, "zero counts should be pruned");
            Assert.AreEqual(3, inv.Count("potion"));
            Assert.AreEqual(1, inv.Count("scroll"));
            Assert.AreEqual(0, inv.Count("key"));
        }

        [Test]
        public void Ctor_DefensiveCopy()
        {
            var initial = new Dictionary<string, int>(StringComparer.Ordinal) { { "potion", 3 } };
            var inv = new NpcInventory(initial);

            initial["potion"] = 99; // outside mutation must not leak in
            Assert.AreEqual(3, inv.Count("potion"));
        }

        [Test]
        public void Ctor_RejectsNegativeCounts()
        {
            var bad = new Dictionary<string, int>(StringComparer.Ordinal) { { "x", -1 } };
            Assert.Throws<ArgumentException>(() => new NpcInventory(bad));
        }

        [Test]
        public void Add_NewKey_AndAccumulates()
        {
            var inv = new NpcInventory();
            inv.Add("potion", 2);
            inv.Add("potion", 3);
            Assert.AreEqual(5, inv.Count("potion"));
            Assert.AreEqual(1, inv.DistinctItemCount);
        }

        [Test]
        public void Add_RejectsNonPositive()
        {
            var inv = new NpcInventory();
            Assert.Throws<ArgumentOutOfRangeException>(() => inv.Add("x", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => inv.Add("x", -1));
        }

        [Test]
        public void Remove_DecrementsAndPrunesAtZero()
        {
            var inv = new NpcInventory(new Dictionary<string, int>(StringComparer.Ordinal) { { "ore", 5 } });
            Assert.IsTrue(inv.Remove("ore", 2));
            Assert.AreEqual(3, inv.Count("ore"));

            Assert.IsTrue(inv.Remove("ore", 3));
            Assert.AreEqual(0, inv.Count("ore"));
            Assert.AreEqual(0, inv.DistinctItemCount, "fully-depleted entries must be pruned");
        }

        [Test]
        public void Remove_FailsIfInsufficient_AndDoesNotMutate()
        {
            var inv = new NpcInventory(new Dictionary<string, int>(StringComparer.Ordinal) { { "ore", 2 } });
            Assert.IsFalse(inv.Remove("ore", 3), "remove past stock must fail");
            Assert.AreEqual(2, inv.Count("ore"), "failed remove must not mutate");

            Assert.IsFalse(inv.Remove("missing", 1));
        }

        [Test]
        public void Stock_ExposesLiveDictionary()
        {
            var inv = new NpcInventory(new Dictionary<string, int>(StringComparer.Ordinal) { { "ore", 1 } });
            Assert.IsTrue(inv.Stock.ContainsKey("ore"));
            Assert.AreEqual(1, inv.Stock["ore"]);
        }

        [Test]
        public void SnapshotCopy_IsIndependent()
        {
            var inv = new NpcInventory(new Dictionary<string, int>(StringComparer.Ordinal) { { "ore", 1 } });
            var copy = inv.SnapshotCopy();

            inv.Add("ore", 10);
            Assert.AreEqual(1,  copy["ore"], "snapshot copy must be independent");
            Assert.AreEqual(11, inv.Count("ore"));
        }

        [Test]
        public void NullKey_Throws()
        {
            var inv = new NpcInventory();
            Assert.Throws<ArgumentNullException>(() => inv.Add(null, 1));
            Assert.Throws<ArgumentNullException>(() => inv.Remove(null, 1));
            Assert.Throws<ArgumentNullException>(() => inv.Count(null));
        }
    }
}
