using System;
using NUnit.Framework;
using ChaosWorld.Core.Events.Domain;

namespace ChaosWorld.Infrastructure.Event.Tests
{
    [TestFixture]
    public sealed class EventScopeTests
    {
        [Test]
        public void Dispose_unsubscribes_every_subscription_in_the_scope()
        {
            var bus   = new EventBus();
            int hits  = 0;
            using (var scope = new EventScope(bus))
            {
                scope.Subscribe<DashUsed>(_    => hits++);
                scope.Subscribe<EnemyKilled>(_ => hits++);

                bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
                bus.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));
                Assert.AreEqual(2, hits);
                Assert.AreEqual(2, scope.SubscriptionCount);
            }

            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
            bus.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));
            Assert.AreEqual(2, hits);
            Assert.AreEqual(0, bus.SubscriberCount<DashUsed>());
            Assert.AreEqual(0, bus.SubscriberCount<EnemyKilled>());
        }

        [Test]
        public void Multiple_scopes_are_independent()
        {
            var bus = new EventBus();
            int a = 0, b = 0;

            var scopeA = new EventScope(bus);
            scopeA.Subscribe<DashUsed>(_ => a++);
            var scopeB = new EventScope(bus);
            scopeB.Subscribe<DashUsed>(_ => b++);

            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
            scopeA.Dispose();
            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));

            Assert.AreEqual(1, a);
            Assert.AreEqual(2, b);
            scopeB.Dispose();
        }

        [Test]
        public void Subscribe_after_dispose_throws()
        {
            var bus   = new EventBus();
            var scope = new EventScope(bus);
            scope.Dispose();

            Assert.Throws<ObjectDisposedException>(
                () => scope.Subscribe<DashUsed>(_ => { }));
        }

        [Test]
        public void Double_dispose_is_safe()
        {
            var bus   = new EventBus();
            var scope = new EventScope(bus);
            scope.Subscribe<DashUsed>(_ => { });
            scope.Dispose();
            Assert.DoesNotThrow(() => scope.Dispose());
        }
    }
}
