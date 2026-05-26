using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Boss.Tests
{
    /// <summary>
    /// In-test event bus. Identical shape to the one used by the Weapon
    /// and Combat test suites — Infrastructure.Event is a Bootstrap-only
    /// leaf, so tests can't reference the production bus by policy.
    /// </summary>
    internal sealed class RecordingBus : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>>      _handlers = new Dictionary<Type, List<Delegate>>();
        private readonly Dictionary<long, (Type, Delegate)>    _byToken  = new Dictionary<long, (Type, Delegate)>();
        private long _nextId = 1;

        public readonly List<object> Log = new List<object>();

        public SubscriptionToken Subscribe<T>(Action<T> handler) where T : struct, IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            return Add<T>(handler);
        }

        public SubscriptionToken Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            // IEventHandler.Handle is `in T` while Action<T> is by-value; adapt via lambda.
            Action<T> adapter = e => handler.Handle(in e);
            return Add<T>(adapter);
        }

        private SubscriptionToken Add<T>(Delegate handler) where T : struct, IEvent
        {
            if (!_handlers.TryGetValue(typeof(T), out var list))
                _handlers[typeof(T)] = list = new List<Delegate>();
            list.Add(handler);
            long id = _nextId++;
            _byToken[id] = (typeof(T), handler);
            return new SubscriptionToken(id);
        }

        public bool Unsubscribe(SubscriptionToken token)
        {
            if (!_byToken.TryGetValue(token.Id, out var pair)) return false;
            _byToken.Remove(token.Id);
            return _handlers.TryGetValue(pair.Item1, out var list) && list.Remove(pair.Item2);
        }

        public void Publish<T>(in T evt) where T : struct, IEvent
        {
            Log.Add(evt);
            if (!_handlers.TryGetValue(typeof(T), out var list)) return;
            foreach (var d in list.ToArray())
                ((Action<T>)d).Invoke(evt);
        }

        public IEnumerable<T> Of<T>() where T : struct, IEvent
        {
            foreach (var e in Log)
                if (e is T t) yield return t;
        }

        public int CountOf<T>() where T : struct, IEvent
        {
            int n = 0;
            foreach (var e in Log) if (e is T) n++;
            return n;
        }
    }

    /// <summary>Trivial <see cref="IBossTarget"/> stand-in: id only.</summary>
    internal sealed class TestTarget : IBossTarget
    {
        public string TargetId { get; }
        public TestTarget(string id) { TargetId = id; }
    }

    /// <summary>Trivial <see cref="IBoss"/> stand-in wrapping a definition.</summary>
    internal sealed class TestBoss : IBoss
    {
        public BossDefinition Definition { get; }
        public TestBoss(BossDefinition def) { Definition = def; }
    }

    /// <summary>Static helpers for building deterministic test bosses.</summary>
    internal static class Defs
    {
        public static BossDefinition ThreePhaseBoss(string id = "scripted")
        {
            var behaviors = new List<BossBehavior>
            {
                new BossBehavior(
                    id:                "B1",
                    patterns:          new[] { "a", "b" },
                    baseDamage:        10,
                    baseRange:         100,
                    baseCooldownTicks: 60L),
                new BossBehavior(
                    id:                "B2",
                    patterns:          new[] { "a", "c" },
                    baseDamage:        20,
                    baseRange:         100,
                    baseCooldownTicks: 50L),
                new BossBehavior(
                    id:                "B3",
                    patterns:          new[] { "c", "d", "e" },
                    baseDamage:        30,
                    baseRange:         100,
                    baseCooldownTicks: 40L),
            };

            var phases = new List<BossPhase>
            {
                new BossPhase("P1", 100, 100, 100, "B1"),
                new BossPhase("P2",  60, 120,  90, "B2"),
                new BossPhase("P3",  25, 150,  80, "B3"),
            };

            return new BossDefinition(
                id:            id,
                displayName:   id,
                baseMaxHealth: 1000,
                phases:        phases,
                behaviors:     behaviors);
        }
    }
}
