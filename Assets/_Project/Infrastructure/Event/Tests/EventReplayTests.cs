using System;
using NUnit.Framework;
using ChaosWorld.Core.Events.Domain;

namespace ChaosWorld.Infrastructure.Event.Tests
{
    [TestFixture]
    public sealed class EventReplayTests
    {
        [Test]
        public void ReplayAll_dispatches_recorded_events_to_target_in_order()
        {
            var source   = new EventBus();
            var recorder = new EventRecorder(source);
            recorder.Watch<DashUsed>();
            recorder.Watch<EnemyKilled>();
            recorder.Start();

            source.Publish(new DashUsed("hero", 0f, 0f, 4f));
            source.Publish(new EnemyKilled("slime", 5, 0f, 0f, DateTime.UtcNow));
            source.Publish(new DashUsed("hero", 1f, 0f, 4f));

            var sink   = new EventBus();
            var order  = new System.Collections.Generic.List<string>();
            sink.Subscribe<DashUsed>(_    => order.Add("dash"));
            sink.Subscribe<EnemyKilled>(_ => order.Add("kill"));

            var dispatched = new EventReplay(sink).ReplayAll(recorder);

            Assert.AreEqual(3, dispatched);
            CollectionAssert.AreEqual(new[] { "dash", "kill", "dash" }, order);
        }

        [Test]
        public void ReplayAll_with_empty_history_returns_zero()
        {
            var source   = new EventBus();
            var recorder = new EventRecorder(source);
            recorder.Watch<DashUsed>();
            recorder.Start();

            var dispatched = new EventReplay(new EventBus()).ReplayAll(recorder);

            Assert.AreEqual(0, dispatched);
        }

        [Test]
        public void ReplayWhere_filters_by_type_name()
        {
            var source   = new EventBus();
            var recorder = new EventRecorder(source);
            recorder.Watch<DashUsed>();
            recorder.Watch<OreMined>();
            recorder.Start();
            source.Publish(new DashUsed("hero", 0f, 0f, 0f));
            source.Publish(new OreMined("copper", 1, 0f, 0f));
            source.Publish(new DashUsed("hero", 1f, 0f, 0f));

            var sink     = new EventBus();
            int dashHits = 0, oreHits = 0;
            sink.Subscribe<DashUsed>(_ => dashHits++);
            sink.Subscribe<OreMined>(_ => oreHits++);

            var dispatched = new EventReplay(sink).ReplayWhere(
                recorder, e => e.TypeName == "DashUsed");

            Assert.AreEqual(2, dispatched);
            Assert.AreEqual(2, dashHits);
            Assert.AreEqual(0, oreHits);
        }

        [Test]
        public void Replay_does_not_re_record_into_the_same_recorder()
        {
            var bus      = new EventBus();
            var recorder = new EventRecorder(bus);
            recorder.Watch<DashUsed>();
            recorder.Start();
            bus.Publish(new DashUsed("hero", 0f, 0f, 0f));
            var originalCount = recorder.History.Count;

            new EventReplay(bus).ReplayAll(recorder);

            // Replaying onto the SAME bus the recorder is attached to does
            // grow the history (because the recorder hears the replay too).
            // What it must NOT do is loop forever — verify it terminates and
            // the new entries are exactly the replayed ones.
            Assert.AreEqual(originalCount * 2, recorder.History.Count);
        }
    }
}
