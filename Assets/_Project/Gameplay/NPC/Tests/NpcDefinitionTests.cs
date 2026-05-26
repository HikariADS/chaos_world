using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    public class NpcDefinitionTests
    {
        [Test]
        public void Ctor_RequiresIdAndDisplayName()
        {
            var offers = new List<NpcOffer> { new NpcOffer("o", OfferKind.Sell, "item", 1, 1) };
            Assert.Throws<ArgumentException>(() => new NpcDefinition(null, "name", offers));
            Assert.Throws<ArgumentException>(() => new NpcDefinition("",   "name", offers));
            Assert.Throws<ArgumentException>(() => new NpcDefinition("id", null,   offers));
            Assert.Throws<ArgumentException>(() => new NpcDefinition("id", "",     offers));
        }

        [Test]
        public void Ctor_RejectsNullOffers()
        {
            Assert.Throws<ArgumentNullException>(() => new NpcDefinition("id", "name", null));
        }

        [Test]
        public void Ctor_RejectsDuplicateOfferIds()
        {
            var offers = new List<NpcOffer>
            {
                new NpcOffer("dup", OfferKind.Sell, "a", 1, 1),
                new NpcOffer("dup", OfferKind.Buy,  "b", 1, 1),
            };
            Assert.Throws<ArgumentException>(() => new NpcDefinition("id", "name", offers));
        }

        [Test]
        public void Offers_AreDefensivelyCopied()
        {
            var offers = new List<NpcOffer> { new NpcOffer("o", OfferKind.Sell, "x", 1, 1) };
            var def = new NpcDefinition("id", "name", offers);

            offers.Add(new NpcOffer("o2", OfferKind.Sell, "y", 1, 1));
            Assert.AreEqual(1, def.Offers.Count, "post-construction mutations to the input must not leak");
        }

        [Test]
        public void TryGetOffer_HitsAndMisses()
        {
            var offers = new List<NpcOffer>
            {
                new NpcOffer("o1", OfferKind.Sell, "a", 10, 2),
                new NpcOffer("o2", OfferKind.Buy,  "b",  5, 4),
            };
            var def = new NpcDefinition("id", "name", offers);

            Assert.IsTrue(def.TryGetOffer("o1", out var o1));
            Assert.AreEqual("a", o1.ItemId);
            Assert.IsTrue(def.TryGetOffer("o2", out var o2));
            Assert.AreEqual(OfferKind.Buy, o2.Kind);

            Assert.IsFalse(def.TryGetOffer("missing", out _));
            Assert.IsFalse(def.TryGetOffer(null, out _));
        }

        [Test]
        public void InitialStock_NullDefaultsToEmpty_AndIsCopied()
        {
            var def1 = new NpcDefinition("id", "name", new List<NpcOffer>());
            Assert.AreEqual(0, def1.InitialStock.Count);

            var stock = new Dictionary<string, int>(StringComparer.Ordinal) { { "x", 3 }, { "y", 0 } };
            var def2 = new NpcDefinition("id", "name", new List<NpcOffer>(), stock);
            Assert.AreEqual(1, def2.InitialStock.Count, "zeros pruned");
            Assert.AreEqual(3, def2.InitialStock["x"]);

            stock["x"] = 99; // post-mutation must not leak
            Assert.AreEqual(3, def2.InitialStock["x"]);
        }

        [Test]
        public void InitialStock_RejectsNegativeCounts()
        {
            var bad = new Dictionary<string, int>(StringComparer.Ordinal) { { "x", -1 } };
            Assert.Throws<ArgumentException>(() => new NpcDefinition("id", "name", new List<NpcOffer>(), bad));
        }

        [Test]
        public void CreateFreshInventory_SeedsFromInitialStock_AndIndependent()
        {
            var stock = new Dictionary<string, int>(StringComparer.Ordinal) { { "potion", 3 } };
            var def   = new NpcDefinition("id", "name", new List<NpcOffer>(), stock);

            var inv1 = def.CreateFreshInventory();
            var inv2 = def.CreateFreshInventory();

            Assert.AreEqual(3, inv1.Count("potion"));
            Assert.AreEqual(3, inv2.Count("potion"));

            inv1.Remove("potion", 3);
            Assert.AreEqual(0, inv1.Count("potion"));
            Assert.AreEqual(3, inv2.Count("potion"), "fresh inventories must be independent");
        }
    }
}
