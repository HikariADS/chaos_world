using System;
using NUnit.Framework;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    public class NpcOfferTests
    {
        [Test]
        public void Ctor_RejectsEmptyOrNullStrings()
        {
            Assert.Throws<ArgumentException>(() => new NpcOffer(null, OfferKind.Sell, "item", 1, 1));
            Assert.Throws<ArgumentException>(() => new NpcOffer("",   OfferKind.Sell, "item", 1, 1));
            Assert.Throws<ArgumentException>(() => new NpcOffer("id", OfferKind.Sell, null,   1, 1));
            Assert.Throws<ArgumentException>(() => new NpcOffer("id", OfferKind.Sell, "",     1, 1));
        }

        [Test]
        public void Ctor_RejectsNegativeNumbers()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcOffer("id", OfferKind.Sell, "item", -1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new NpcOffer("id", OfferKind.Sell, "item",  1, -1));
        }

        [Test]
        public void Ctor_AcceptsZeroPriceAndZeroCount()
        {
            var o = new NpcOffer("id", OfferKind.Sell, "item", 0, 0);
            Assert.AreEqual(0, o.BasePrice);
            Assert.AreEqual(0, o.MaxCount);
        }

        [Test]
        public void Equality_ByValue()
        {
            var a = new NpcOffer("id", OfferKind.Sell, "item", 10, 3);
            var b = new NpcOffer("id", OfferKind.Sell, "item", 10, 3);
            Assert.AreEqual(a, b);
            Assert.AreEqual(a.GetHashCode(), b.GetHashCode());

            var c = new NpcOffer("id", OfferKind.Buy, "item", 10, 3);
            Assert.AreNotEqual(a, c);
        }
    }
}
