using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Gameplay.Weapon;

namespace ChaosWorld.Gameplay.Weapon.Tests
{
    /// <summary>
    /// Minimal in-test event bus. The real bus lives in
    /// <c>Infrastructure.Event</c> which is a Bootstrap-only leaf and
    /// therefore cannot be referenced from tests. Mirrors the bus from
    /// the Combat tests so behavior assertions are consistent across
    /// gameplay modules.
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

    /// <summary>Trivial <see cref="IWeaponUser"/> stand-in: just an id.</summary>
    internal sealed class TestUser : IWeaponUser
    {
        public string UserId { get; }
        public TestUser(string id) { UserId = id; }
    }

    /// <summary>Trivial <see cref="IWeapon"/> stand-in wrapping a <see cref="WeaponDefinition"/>.</summary>
    internal sealed class TestWeapon : IWeapon
    {
        public WeaponDefinition Definition { get; }

        public TestWeapon(
            string     id           = "blade",
            WeaponTier tier         = WeaponTier.Mundane,
            int        baseDamage   = 10,
            int        baseRange    = 100,
            long       baseCooldown = 60L)
        {
            Definition = new WeaponDefinition(id, tier, baseDamage, baseRange, baseCooldown);
        }
    }
}
