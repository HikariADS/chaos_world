using System;
using NUnit.Framework;
using ChaosWorld.Core.Events.Domain;

namespace ChaosWorld.Infrastructure.Event.Tests
{
    [TestFixture]
    public sealed class EventRecorderTests
    {
        [Test]
        public void Watch_then_publish_records_event_when_recording()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus);
            recorder.Watch<EnemyKilled>();
            recorder.Start();

            bus.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));

            Assert.AreEqual(1, recorder.History.Count);
            Assert.AreEqual("EnemyKilled", recorder.History[0].TypeName);
            Assert.IsTrue(recorder.History[0].Payload is EnemyKilled);
        }

        [Test]
        public void Recorder_drops_publish_when_not_started()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus);
            recorder.Watch<EnemyKilled>();

            bus.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));

            Assert.AreEqual(0, recorder.History.Count);
        }

        [Test]
        public void Clear_resets_history_and_ordinals()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus);
            recorder.Watch<OreMined>();
            recorder.Start();

            bus.Publish(new OreMined("copper", 1, 0f, 0f));
            bus.Publish(new OreMined("copper", 2, 0f, 0f));
            recorder.Clear();
            bus.Publish(new OreMined("copper", 3, 0f, 0f));

            Assert.AreEqual(1, recorder.History.Count);
            Assert.AreEqual(0, recorder.History[0].Ordinal);
        }

        [Test]
        public void Watch_is_idempotent()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus);
            recorder.Start();

            recorder.Watch<DashUsed>();
            recorder.Watch<DashUsed>();
            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));

            Assert.AreEqual(1, recorder.History.Count);
        }

        [Test]
        public void Multiple_event_types_share_a_single_ordinal_stream()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus);
            recorder.Watch<DashUsed>();
            recorder.Watch<EnemyKilled>();
            recorder.Start();

            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
            bus.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));
            bus.Publish(new DashUsed("hero", 1f, 0f, 4f));

            Assert.AreEqual(3, recorder.History.Count);
            Assert.AreEqual(0, recorder.History[0].Ordinal);
            Assert.AreEqual(1, recorder.History[1].Ordinal);
            Assert.AreEqual(2, recorder.History[2].Ordinal);
            Assert.AreEqual("DashUsed",    recorder.History[0].TypeName);
            Assert.AreEqual("EnemyKilled", recorder.History[1].TypeName);
            Assert.AreEqual("DashUsed",    recorder.History[2].TypeName);
        }

        [Test]
        public void Unwatch_detaches_subscription()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus);
            recorder.Watch<OreMined>();
            recorder.Start();

            Assert.IsTrue(recorder.Unwatch<OreMined>());
            bus.Publish(new OreMined("gold", 1, 0f, 0f));

            Assert.AreEqual(0, recorder.History.Count);
            Assert.AreEqual(0, bus.SubscriberCount<OreMined>());
        }

        [Test]
        public void Capacity_evicts_oldest_entry_when_full()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus) { Capacity = 2 };
            recorder.Watch<OreMined>();
            recorder.Start();

            bus.Publish(new OreMined("copper", 1, 0f, 0f));
            bus.Publish(new OreMined("copper", 2, 0f, 0f));
            bus.Publish(new OreMined("copper", 3, 0f, 0f));

            Assert.AreEqual(2, recorder.History.Count);
            Assert.AreEqual(1, recorder.History[0].Ordinal);
            Assert.AreEqual(2, recorder.History[1].Ordinal);
        }
    }
}
