using System;
using System.Linq;
using NUnit.Framework;
using ChaosWorld.Gameplay.NPC.Events;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    public class NpcRuntimeTests
    {
        private NpcRuntime    _runtime;
        private RecordingBus  _bus;
        private NpcDefinition _merchant;
        private TestVisitor   _player;

        [SetUp]
        public void Setup()
        {
            _bus       = new RecordingBus();
            _runtime   = new NpcRuntime(new NpcResolver(), _bus);
            _merchant  = Fixtures.Merchant();
            _player    = new TestVisitor("player");
        }

        // ----- Construction -----

        [Test]
        public void Ctor_RejectsNullResolver()
        {
            Assert.Throws<ArgumentNullException>(() => new NpcRuntime(null));
        }

        [Test]
        public void Ctor_AllowsNullBus()
        {
            var rt = new NpcRuntime(new NpcResolver()); // no bus
            Assert.DoesNotThrow(() => rt.Spawn(_merchant, 0));
        }

        // ----- Spawn / Despawn -----

        [Test]
        public void Spawn_FreshInstance_PublishesEvent()
        {
            INpc npc = _runtime.Spawn(_merchant, 100);
            Assert.AreEqual("merchant", npc.NpcId);
            Assert.IsTrue(npc.IsActive);
            Assert.AreEqual(100, npc.SpawnedAtTicks);
            Assert.AreEqual(1, _bus.CountOf<NpcSpawned>());
        }

        [Test]
        public void Spawn_SeedsInventoryFromDefinition()
        {
            INpc npc = _runtime.Spawn(_merchant, 0);
            var snap = _runtime.Snapshot(0);
            Assert.AreEqual(5, snap.Stock("merchant", "potion"));
            Assert.AreEqual(5, snap.RemainingOffer("merchant", "sell.potion"));
            Assert.AreEqual(4, snap.RemainingOffer("merchant", "buy.ore"));
        }

        [Test]
        public void Spawn_AfterDespawn_RefreshesStockAndOffers_PreservesAffinity()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.Trade("merchant", _player, "sell.potion", 5, 1);          // consumes all potions
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, 2);

            int affAfterAttack = _runtime.EvaluateAffinity("merchant", "player").Value;
            // affinity = (+1 trade) - 10 attack = -9
            Assert.AreEqual(-9, affAfterAttack);

            _runtime.Despawn("merchant", 3);
            Assert.IsFalse(_runtime.TryGetNpc("merchant", out var inst1) ? inst1.IsActive : false);

            _runtime.Spawn(_merchant, 10);

            var snap = _runtime.Snapshot(10);
            Assert.IsTrue (snap.IsActive("merchant"));
            Assert.AreEqual(5, snap.Stock("merchant", "potion"),                   "stock refreshed on respawn");
            Assert.AreEqual(5, snap.RemainingOffer("merchant", "sell.potion"),     "offer counter refreshed on respawn");
            Assert.AreEqual(-9, snap.Affinity("player", "merchant"),               "affinity preserved across despawn/respawn");
        }

        [Test]
        public void Spawn_IdempotentWhenAlreadyActive()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.Spawn(_merchant, 0);
            Assert.AreEqual(1, _bus.CountOf<NpcSpawned>(), "no NpcSpawned should fire on already-active");
        }

        [Test]
        public void Spawn_ConflictingDefinitionThrows()
        {
            _runtime.Spawn(_merchant, 0);

            var differentMerchant = new NpcDefinition(
                "merchant", "Different", new System.Collections.Generic.List<NpcOffer>());
            Assert.Throws<InvalidOperationException>(() => _runtime.Spawn(differentMerchant, 1));
        }

        [Test]
        public void Despawn_PublishesEvent_AndIsIdempotent()
        {
            _runtime.Spawn(_merchant, 0);
            Assert.IsTrue (_runtime.Despawn("merchant", 1));
            Assert.AreEqual(1, _bus.CountOf<NpcDespawned>());
            Assert.IsFalse(_runtime.Despawn("merchant", 2), "second despawn is a no-op");
            Assert.AreEqual(1, _bus.CountOf<NpcDespawned>());
        }

        [Test]
        public void Despawn_UnknownNpcIsNoOp()
        {
            Assert.IsFalse(_runtime.Despawn("ghost", 0));
            Assert.AreEqual(0, _bus.CountOf<NpcDespawned>());
        }

        [Test]
        public void Despawn_RejectsNull()
        {
            Assert.IsFalse(_runtime.Despawn(null, 0));
        }

        // ----- Trade -----

        [Test]
        public void Trade_SellOffer_NeutralAffinity_AppliesSpecMultiplier()
        {
            _runtime.Spawn(_merchant, 0);

            // base price 20, affinity 0 → multiplier 200 → 20 × 200 / 100 = 40 per potion
            NpcTrade t = _runtime.Trade("merchant", _player, "sell.potion", 2, 10);

            Assert.IsTrue(t.Success);
            Assert.AreEqual(TradeFailure.None, t.FailureReason);
            Assert.AreEqual(40, t.PricePerUnit);
            Assert.AreEqual(80, t.TotalPrice);
            Assert.AreEqual(OfferKind.Sell, t.Kind);
            Assert.AreEqual("potion", t.ItemId);
            Assert.AreEqual( 0, t.AffinityBefore);
            Assert.AreEqual( 1, t.AffinityAfter, "trade gain = +1");
            Assert.AreEqual(10, t.TimestampTicks);
            Assert.AreEqual(1, _bus.CountOf<NpcTraded>());
            Assert.AreEqual(1, _bus.CountOf<NpcAffinityChanged>());
        }

        [Test]
        public void Trade_SellOffer_DecrementsStockAndOfferCounter()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.Trade("merchant", _player, "sell.potion", 2, 0);
            var snap = _runtime.Snapshot(0);
            Assert.AreEqual(3, snap.Stock("merchant", "potion"));
            Assert.AreEqual(3, snap.RemainingOffer("merchant", "sell.potion"));
        }

        [Test]
        public void Trade_BuyOffer_IncrementsStockAndDecrementsOfferCounter()
        {
            _runtime.Spawn(_merchant, 0);
            // base price 10, affinity 0 → 100/200 = 5 per ore (inverse formula)
            NpcTrade t = _runtime.Trade("merchant", _player, "buy.ore", 3, 0);

            Assert.IsTrue(t.Success);
            Assert.AreEqual(5,  t.PricePerUnit);
            Assert.AreEqual(15, t.TotalPrice);
            Assert.AreEqual(OfferKind.Buy, t.Kind);

            var snap = _runtime.Snapshot(0);
            Assert.AreEqual(3, snap.Stock("merchant", "ore"), "buy adds to NPC inventory");
            Assert.AreEqual(1, snap.RemainingOffer("merchant", "buy.ore"));
        }

        [Test]
        public void Trade_PriceTracksAffinitySwing()
        {
            _runtime.Spawn(_merchant, 0);

            // Drive affinity DOWN with attacks: 0 → -10 → -20 → ... → -100
            for (int i = 0; i < 11; i++)
                _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, i);
            Assert.AreEqual(-100, _runtime.EvaluateAffinity("merchant", "player").Value);

            // base 20 at affinity -100 → multiplier 300 → 60 per potion.
            NpcTrade t = _runtime.Trade("merchant", _player, "sell.potion", 1, 100);
            Assert.IsTrue(t.Success);
            Assert.AreEqual(60, t.PricePerUnit);
        }

        [Test]
        public void Trade_Failure_NpcNotFound()
        {
            NpcTrade t = _runtime.Trade("ghost", _player, "sell.potion", 1, 0);
            Assert.IsFalse(t.Success);
            Assert.AreEqual(TradeFailure.NpcNotFound, t.FailureReason);
            Assert.AreEqual(0, _bus.CountOf<NpcTraded>());
        }

        [Test]
        public void Trade_Failure_NpcDespawned()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.Despawn("merchant", 0);
            NpcTrade t = _runtime.Trade("merchant", _player, "sell.potion", 1, 0);
            Assert.IsFalse(t.Success);
            Assert.AreEqual(TradeFailure.NpcDespawned, t.FailureReason);
        }

        [Test]
        public void Trade_Failure_OfferNotFound()
        {
            _runtime.Spawn(_merchant, 0);
            NpcTrade t = _runtime.Trade("merchant", _player, "nope", 1, 0);
            Assert.IsFalse(t.Success);
            Assert.AreEqual(TradeFailure.OfferNotFound, t.FailureReason);
        }

        [Test]
        public void Trade_Failure_InvalidQuantity()
        {
            _runtime.Spawn(_merchant, 0);
            NpcTrade t = _runtime.Trade("merchant", _player, "sell.potion", 0, 0);
            Assert.IsFalse(t.Success);
            Assert.AreEqual(TradeFailure.InvalidQuantity, t.FailureReason);
        }

        [Test]
        public void Trade_Failure_InsufficientOffer()
        {
            _runtime.Spawn(_merchant, 0);
            NpcTrade t = _runtime.Trade("merchant", _player, "sell.potion", 99, 0);
            Assert.IsFalse(t.Success);
            Assert.AreEqual(TradeFailure.InsufficientOffer, t.FailureReason);
            // No mutation, no events.
            var snap = _runtime.Snapshot(0);
            Assert.AreEqual(5, snap.Stock("merchant", "potion"));
            Assert.AreEqual(0, _bus.CountOf<NpcTraded>());
        }

        [Test]
        public void Trade_FailedAttempts_DoNotMutateState()
        {
            _runtime.Spawn(_merchant, 0);
            int before = _runtime.EvaluateAffinity("merchant", "player").Value;
            _runtime.Trade("merchant", _player, "nope", 1, 0);
            _runtime.Trade("merchant", _player, "sell.potion", 0, 0);
            int after = _runtime.EvaluateAffinity("merchant", "player").Value;
            Assert.AreEqual(before, after, "failed trades must not change affinity");
        }

        [Test]
        public void Trade_NullArgsThrow()
        {
            _runtime.Spawn(_merchant, 0);
            Assert.Throws<ArgumentNullException>(() => _runtime.Trade(null,        _player, "sell.potion", 1, 0));
            Assert.Throws<ArgumentNullException>(() => _runtime.Trade("merchant",  null,    "sell.potion", 1, 0));
            Assert.Throws<ArgumentNullException>(() => _runtime.Trade("merchant",  _player, null,          1, 0));
        }

        // ----- Affinity / interactions -----

        [Test]
        public void EvaluateAffinity_UnseenPair_IsNeutral()
        {
            Assert.AreEqual(NpcAffinity.Neutral, _runtime.EvaluateAffinity("anything", "anyone"));
            Assert.AreEqual(NpcAffinity.Neutral, _runtime.EvaluateAffinity(null, "anyone"));
            Assert.AreEqual(NpcAffinity.Neutral, _runtime.EvaluateAffinity("anything", null));
        }

        [Test]
        public void RecordInteraction_TradeAppliesPlusOne()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Trade, 1);
            Assert.AreEqual(1, _runtime.EvaluateAffinity("merchant", "player").Value);

            var ev = _bus.Of<NpcAffinityChanged>().Single();
            Assert.AreEqual(0, ev.Previous);
            Assert.AreEqual(1, ev.Current);
            Assert.AreEqual(InteractionKind.Trade, ev.Reason);
        }

        [Test]
        public void RecordInteraction_AttackAppliesMinusTen()
        {
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, 0);
            Assert.AreEqual(-10, _runtime.EvaluateAffinity("merchant", "player").Value);
        }

        [Test]
        public void RecordInteraction_KillAppliesMinusFifty_AndKillsAndDespawns()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Kill, 5);

            Assert.AreEqual(-50, _runtime.EvaluateAffinity("merchant", "player").Value);

            Assert.AreEqual(1, _bus.CountOf<NpcAffinityChanged>());
            Assert.AreEqual(1, _bus.CountOf<NpcKilled>());
            Assert.AreEqual(1, _bus.CountOf<NpcDespawned>());

            // Order: NpcAffinityChanged → NpcKilled → NpcDespawned (after the
            // initial NpcSpawned).
            var types = _bus.Log.Select(e => e.GetType()).ToList();
            int idxSpawn   = types.IndexOf(typeof(NpcSpawned));
            int idxAff     = types.IndexOf(typeof(NpcAffinityChanged));
            int idxKill    = types.IndexOf(typeof(NpcKilled));
            int idxDesp    = types.IndexOf(typeof(NpcDespawned));
            Assert.Less(idxSpawn, idxAff);
            Assert.Less(idxAff,   idxKill);
            Assert.Less(idxKill,  idxDesp);

            Assert.IsTrue(_runtime.TryGetNpc("merchant", out var inst));
            Assert.IsFalse(inst.IsActive, "kill must despawn the instance");
        }

        [Test]
        public void RecordInteraction_KillOnAlreadyDespawnedNpc_DoesNotDoubleDespawn()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.Despawn("merchant", 1);
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Kill, 2);
            // One Despawn from the explicit call, none from the kill path.
            Assert.AreEqual(1, _bus.CountOf<NpcDespawned>());
            Assert.AreEqual(1, _bus.CountOf<NpcKilled>());
        }

        [Test]
        public void RecordInteraction_ClampedNoOp_DoesNotPublishAffinityChanged()
        {
            // floor first.
            for (int i = 0; i < 11; i++)
                _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, i);
            Assert.AreEqual(-100, _runtime.EvaluateAffinity("merchant", "player").Value);

            int before = _bus.CountOf<NpcAffinityChanged>();
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, 100);
            int after = _bus.CountOf<NpcAffinityChanged>();
            Assert.AreEqual(before, after, "no event when clamped delta has no observable change");
        }

        [Test]
        public void RecordInteraction_NullArgsThrow()
        {
            Assert.Throws<ArgumentNullException>(() => _runtime.RecordInteraction(null,      _player, InteractionKind.Trade, 0));
            Assert.Throws<ArgumentNullException>(() => _runtime.RecordInteraction("merchant", null,   InteractionKind.Trade, 0));
            Assert.Throws<ArgumentException>    (() => _runtime.RecordInteraction("merchant", new TestVisitor(""), InteractionKind.Trade, 0));
        }

        [Test]
        public void RecordInteraction_PerVisitorScoping()
        {
            var other = new TestVisitor("other");
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, 0);
            _runtime.RecordInteraction("merchant", other,   InteractionKind.Trade,  1);

            Assert.AreEqual(-10, _runtime.EvaluateAffinity("merchant", "player").Value);
            Assert.AreEqual(  1, _runtime.EvaluateAffinity("merchant", "other").Value);
        }

        [Test]
        public void RecordInteraction_PerNpcScoping()
        {
            _runtime.RecordInteraction("merchant",   _player, InteractionKind.Attack, 0);
            _runtime.RecordInteraction("blacksmith", _player, InteractionKind.Trade,  1);

            Assert.AreEqual(-10, _runtime.EvaluateAffinity("merchant",   "player").Value);
            Assert.AreEqual(  1, _runtime.EvaluateAffinity("blacksmith", "player").Value);
        }

        // ----- Snapshot -----

        [Test]
        public void Snapshot_IsDefensiveCopy()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, 0);

            var snap = _runtime.Snapshot(99);

            // mutate runtime; snapshot must not change
            _runtime.RecordInteraction("merchant", _player, InteractionKind.Attack, 0);

            Assert.AreEqual(-10, snap.Affinity("player", "merchant"));
            Assert.AreEqual(-20, _runtime.EvaluateAffinity("merchant", "player").Value);
        }

        [Test]
        public void Snapshot_IncludesDespawnedNpcs()
        {
            _runtime.Spawn(_merchant, 0);
            _runtime.Despawn("merchant", 1);
            var snap = _runtime.Snapshot(2);
            Assert.Contains("merchant", snap.KnownNpcIds.ToList());
            Assert.IsFalse(snap.IsActive("merchant"));
        }

        [Test]
        public void Snapshot_TimestampIsAsRequested()
        {
            Assert.AreEqual(42, _runtime.Snapshot(42).TimestampTicks);
        }

        // ----- Determinism -----

        [Test]
        public void Sequence_IsDeterministic()
        {
            var bus1 = new RecordingBus();
            var bus2 = new RecordingBus();
            var rt1 = new NpcRuntime(new NpcResolver(), bus1);
            var rt2 = new NpcRuntime(new NpcResolver(), bus2);

            Action<NpcRuntime, RecordingBus> drive = (rt, bus) =>
            {
                rt.Spawn(Fixtures.Merchant(), 0);
                rt.Trade("merchant", _player, "sell.potion", 2, 1);
                rt.RecordInteraction("merchant", _player, InteractionKind.Attack, 2);
                rt.Trade("merchant", _player, "buy.ore", 1, 3);
                rt.RecordInteraction("merchant", new TestVisitor("other"), InteractionKind.Trade, 4);
            };
            drive(rt1, bus1);
            drive(rt2, bus2);

            var snap1 = rt1.Snapshot(99);
            var snap2 = rt2.Snapshot(99);

            Assert.AreEqual(snap1.Stock("merchant", "potion"),     snap2.Stock("merchant", "potion"));
            Assert.AreEqual(snap1.Stock("merchant", "ore"),         snap2.Stock("merchant", "ore"));
            Assert.AreEqual(snap1.Affinity("player", "merchant"),   snap2.Affinity("player", "merchant"));
            Assert.AreEqual(snap1.Affinity("other",  "merchant"),   snap2.Affinity("other",  "merchant"));
            Assert.AreEqual(bus1.CountOf<NpcTraded>(),              bus2.CountOf<NpcTraded>());
            Assert.AreEqual(bus1.CountOf<NpcAffinityChanged>(),     bus2.CountOf<NpcAffinityChanged>());
        }
    }
}
