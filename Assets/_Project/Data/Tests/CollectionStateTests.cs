using System.Collections.Generic;
using NUnit.Framework;
using ChaosWorld.Data.Runtime;
using Entry = ChaosWorld.Data.Runtime.InventoryState.InventoryEntry;

namespace ChaosWorld.Data.Tests
{
    public sealed class CollectionStateTests
    {
        // ---------------- InventoryState ----------------

        [Test]
        public void Inventory_Empty_HasZeroCapacity_NoSlots()
        {
            var inv = InventoryState.Empty;

            Assert.AreEqual(0, inv.Capacity);
            Assert.AreEqual(0, inv.Currency);
            Assert.NotNull(inv.Slots);
            Assert.AreEqual(0, inv.Slots.Count);
        }

        [Test]
        public void Inventory_WithSlots_DoesNotMutateOriginal()
        {
            var inv = new InventoryState(capacity: 4, currency: 50);
            var slots = new List<Entry>
            {
                new Entry("iron_ore", 3),
                new Entry("wood",     7),
            };

            var inv2 = inv.With(slots: slots);

            Assert.AreEqual(0, inv.Slots.Count);
            Assert.AreEqual(2, inv2.Slots.Count);
            Assert.AreEqual("iron_ore", inv2.Slots[0].ItemId);
            Assert.AreEqual(3,          inv2.Slots[0].Quantity);
        }

        [Test]
        public void InventoryEntry_NegativeQuantity_Clamped()
        {
            var e = new Entry("gold", -5);
            Assert.AreEqual(0, e.Quantity);
        }

        [Test]
        public void InventoryEntry_NullId_BecomesEmptyString()
        {
            var e = new Entry(null, 2);
            Assert.AreEqual(string.Empty, e.ItemId);
        }

        // ---------------- SkillState ----------------

        [Test]
        public void Skill_Empty_NoSkills_NoPoints()
        {
            var s = SkillState.Empty;

            Assert.AreEqual(0, s.SkillPoints);
            Assert.AreEqual(0, s.UnlockedSkillIds.Count);
            Assert.AreEqual(0, s.ActiveSkillIds.Count);
        }

        [Test]
        public void Skill_With_AddsUnlockedAndActive()
        {
            var s = new SkillState(skillPoints: 3);
            var unlocked = new List<string> { "dash", "double_jump", "parry" };
            var active   = new List<string> { "dash", "parry" };

            var s2 = s.With(unlockedSkillIds: unlocked, activeSkillIds: active);

            Assert.AreEqual(3, s2.UnlockedSkillIds.Count);
            Assert.AreEqual(2, s2.ActiveSkillIds.Count);
            Assert.AreEqual(0, s.UnlockedSkillIds.Count, "original untouched");
        }

        // ---------------- BossState ----------------

        [Test]
        public void Boss_Empty_NoActiveEncounter()
        {
            var b = BossState.Empty;

            Assert.IsFalse(b.IsActiveEncounter);
            Assert.AreEqual(0, b.EncounterCount);
            Assert.AreEqual(0, b.DefeatedBossIds.Count);
        }

        [Test]
        public void Boss_With_CurrentBossId_FlipsIsActive()
        {
            var b1 = BossState.Empty;
            var b2 = b1.With(currentBossId: "magma_lord", currentPhase: 2, encounterCount: 4);

            Assert.IsTrue(b2.IsActiveEncounter);
            Assert.AreEqual("magma_lord", b2.CurrentBossId);
            Assert.AreEqual(2, b2.CurrentPhase);
            Assert.AreEqual(4, b2.EncounterCount);
            Assert.IsFalse(b1.IsActiveEncounter, "original untouched");
        }

        [Test]
        public void Boss_With_DefeatedList_DoesNotMutatePrevious()
        {
            var b1 = BossState.Empty;
            var b2 = b1.With(defeatedBossIds: new List<string> { "magma_lord" });

            Assert.AreEqual(0, b1.DefeatedBossIds.Count);
            Assert.AreEqual(1, b2.DefeatedBossIds.Count);
        }

        [Test]
        public void Boss_With_EncounterCount_Increments()
        {
            var b1 = new BossState(currentBossId: "magma_lord", encounterCount: 2);
            var b2 = b1.With(encounterCount: b1.EncounterCount + 1);

            Assert.AreEqual(2, b1.EncounterCount);
            Assert.AreEqual(3, b2.EncounterCount);
            Assert.AreEqual("magma_lord", b2.CurrentBossId, "other fields carry forward");
        }
    }
}
