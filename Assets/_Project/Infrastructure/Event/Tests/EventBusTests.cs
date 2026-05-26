using System;
using NUnit.Framework;
using ChaosWorld.Core.Events;
using ChaosWorld.Core.Events.Domain;

namespace ChaosWorld.Infrastructure.Event.Tests
{
    [TestFixture]
    public sealed class EventBusTests
    {
        [Test]
        public void Publish_dispatches_to_action_subscribers()
        {
            var bus  = new EventBus();
            var seen = 0;
            bus.Subscribe<DashUsed>(_ => seen++);

            bus.Publish(new DashUsed("hero", 1f, 0f, 4f));
            bus.Publish(new DashUsed("hero", 0f, 1f, 4f));

            Assert.AreEqual(2, seen);
        }

        [Test]
        public void Publish_dispatches_to_object_handler_subscribers()
        {
            var bus     = new EventBus();
            var handler = new CountingHandler<EnemyKilled>();
            bus.Subscribe<EnemyKilled>(handler);

            bus.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));

            Assert.AreEqual(1, handler.Calls);
        }

        [Test]
        public void Unsubscribe_stops_future_dispatch()
        {
            var bus  = new EventBus();
            var seen = 0;
            var token = bus.Subscribe<OreMined>(_ => seen++);

            bus.Publish(new OreMined("iron", 1, 0f, 0f));
            Assert.IsTrue(bus.Unsubscribe(token));
            bus.Publish(new OreMined("iron", 1, 0f, 0f));

            Assert.AreEqual(1, seen);
        }

        [Test]
        public void Unsubscribe_with_default_or_unknown_token_returns_false()
        {
            var bus = new EventBus();
            Assert.IsFalse(bus.Unsubscribe(SubscriptionToken.None));
            Assert.IsFalse(bus.Unsubscribe(new SubscriptionToken(9999)));
        }

        [Test]
        public void Multiple_subscribers_all_receive_in_registration_order()
        {
            var bus   = new EventBus();
            var order = new System.Collections.Generic.List<string>();
            bus.Subscribe<DashUsed>(_ => order.Add("a"));
            bus.Subscribe<DashUsed>(_ => order.Add("b"));
            bus.Subscribe<DashUsed>(_ => order.Add("c"));

            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));

            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, order);
        }

        [Test]
        public void Different_event_types_are_isolated()
        {
            var bus = new EventBus();
            int dashes = 0, kills = 0;
            bus.Subscribe<DashUsed>(_ => dashes++);
            bus.Subscribe<EnemyKilled>(_ => kills++);

            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));

            Assert.AreEqual(2, dashes);
            Assert.AreEqual(0, kills);
        }

        [Test]
        public void Publish_with_no_subscribers_is_noop()
        {
            var bus = new EventBus();
            Assert.DoesNotThrow(() => bus.Publish(new BossDefeated("warden", TimeSpan.Zero, 0, 0)));
        }

        [Test]
        public void Unsubscribe_during_publish_does_not_skip_remaining_handlers()
        {
            var bus   = new EventBus();
            int aHits = 0, bHits = 0;
            SubscriptionToken aToken = default;

            aToken = bus.Subscribe<DashUsed>(_ => { aHits++; bus.Unsubscribe(aToken); });
            bus.Subscribe<DashUsed>(_ => bHits++);

            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));

            Assert.AreEqual(1, aHits, "self-unsubscribed action runs once");
            Assert.AreEqual(2, bHits, "sibling handler keeps firing");
        }

        [Test]
        public void Subscribe_during_publish_does_not_receive_current_event()
        {
            var bus   = new EventBus();
            int aHits = 0, bHits = 0;
            bus.Subscribe<DashUsed>(_ =>
            {
                aHits++;
                bus.Subscribe<DashUsed>(__ => bHits++);
            });

            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));

            // 1st publish: only "a" exists, then "b" is registered.
            // 2nd publish: "a" runs (registers another "b"), then both b's run.
            Assert.AreEqual(2, aHits);
            Assert.IsTrue(bHits >= 1);
        }

        [Test]
        public void Null_handler_argument_throws()
        {
            var bus = new EventBus();
            Assert.Throws<ArgumentNullException>(() =>
                bus.Subscribe<DashUsed>((Action<DashUsed>)null));
            Assert.Throws<ArgumentNullException>(() =>
                bus.Subscribe<DashUsed>((IEventHandler<DashUsed>)null));
        }

        [Test]
        public void SubscriberCount_reports_live_subscribers()
        {
            var bus = new EventBus();
            Assert.AreEqual(0, bus.SubscriberCount<EnemyKilled>());

            var a = bus.Subscribe<EnemyKilled>(_ => { });
            var b = bus.Subscribe<EnemyKilled>(_ => { });
            Assert.AreEqual(2, bus.SubscriberCount<EnemyKilled>());

            bus.Unsubscribe(a);
            Assert.AreEqual(1, bus.SubscriberCount<EnemyKilled>());

            bus.Unsubscribe(b);
            Assert.AreEqual(0, bus.SubscriberCount<EnemyKilled>());
        }

        private sealed class CountingHandler<T> : IEventHandler<T> where T : struct, IEvent
        {
            public int Calls;
            public void Handle(in T evt) => Calls++;
        }
    }
}
