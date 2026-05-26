using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Data.Runtime.Common;
using ChaosWorld.Gameplay.Combat;

namespace ChaosWorld.Gameplay.Combat.Tests
{
    /// <summary>
    /// Minimal in-test event bus. The real bus lives in
    /// <c>Infrastructure.Event</c>, which is a Bootstrap-only leaf and
    /// therefore cannot be referenced from tests. This recording bus
    /// satisfies <see cref="IEventBus"/> with the same semantics, plus a
    /// flat per-type log so tests can assert on what was published.
    /// </summary>
    internal sealed class RecordingBus : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();
        private readonly Dictionary<long, (Type, Delegate)> _byToken = new Dictionary<long, (Type, Delegate)>();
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

    /// <summary>
    /// Minimal <see cref="IAttacker"/> + <see cref="IDamageable"/> stand-in
    /// for combat tests. Mutable, no UnityEngine, no behaviour.
    /// </summary>
    internal sealed class TestEntity : IAttacker, IDamageable
    {
        public string AttackerId => _id;
        public string TargetId   => _id;

        public Position2D Position;
        public float      FacingX;
        public float      FacingY;
        public byte       Faction;

        public int  Health    { get; private set; }
        public int  MaxHealth { get; }
        public bool IsAlive   => Health > 0;
        public bool IsIframed { get; private set; }
        public long IframeUntilTicks { get; private set; }

        Position2D IAttacker  .Position => Position;
        Position2D IDamageable.Position => Position;
        byte       IAttacker  .Faction  => Faction;
        byte       IDamageable.Faction  => Faction;

        private readonly string _id;

        public TestEntity(
            string  id,
            byte    faction      = Faction.Enemy,
            int     health       = 10,
            float   posX         = 0f,
            float   posY         = 0f,
            float   facingX      = 1f,
            float   facingY      = 0f)
        {
            _id       = id;
            Faction   = faction;
            MaxHealth = health;
            Health    = health;
            Position  = new Position2D(posX, posY);
            FacingX   = facingX;
            FacingY   = facingY;
        }

        public void ReceiveDamage(int amount)
        {
            if (amount < 0) amount = 0;
            Health = Math.Max(0, Health - amount);
        }

        public void GrantIframes(long untilTicks)
        {
            IframeUntilTicks = untilTicks;
            IsIframed        = true;
        }

        /// <summary>Test helper: clear iframes to simulate elapsed time.</summary>
        public void ClearIframes()
        {
            IframeUntilTicks = 0;
            IsIframed        = false;
        }

        /// <summary>Test helper: re-evaluate iframes against the current clock.</summary>
        public void RecalcIframes(long now)
        {
            IsIframed = now < IframeUntilTicks;
        }
    }
}
