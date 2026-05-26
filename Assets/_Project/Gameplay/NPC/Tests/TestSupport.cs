using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.NPC.Tests
{
    /// <summary>
    /// In-test event bus. Same shape as the one used by the Boss /
    /// Weapon / Combat / Ecology test suites — Infrastructure.Event is
    /// a Bootstrap-only leaf, so tests can't reference the production
    /// bus by policy.
    /// </summary>
    internal sealed class RecordingBus : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>>   _handlers = new Dictionary<Type, List<Delegate>>();
        private readonly Dictionary<long, (Type, Delegate)> _byToken  = new Dictionary<long, (Type, Delegate)>();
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

    /// <summary>Trivial <see cref="INpcVisitor"/> stand-in: id only.</summary>
    internal sealed class TestVisitor : INpcVisitor
    {
        public string VisitorId { get; }
        public TestVisitor(string visitorId) { VisitorId = visitorId; }
    }

    internal static class Fixtures
    {
        public static NpcDefinition Merchant()
        {
            var offers = new List<NpcOffer>
            {
                new NpcOffer("sell.potion", OfferKind.Sell, "potion", basePrice: 20, maxCount: 5),
                new NpcOffer("buy.ore",     OfferKind.Buy,  "ore",    basePrice: 10, maxCount: 4),
            };
            var stock = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "potion", 5 },
            };
            return new NpcDefinition("merchant", "Test Merchant", offers, stock);
        }
    }
}
