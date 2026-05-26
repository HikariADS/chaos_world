using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Data.Runtime;

namespace ChaosWorld.Gameplay.Ending.Tests
{
    /// <summary>
    /// In-test event bus — same shape as the one used by the Boss /
    /// Weapon / Combat / Ecology / NPC test suites. The production bus
    /// (Infrastructure.Event) is a Bootstrap-only leaf and is
    /// unavailable to tests by policy.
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

        public int CountOf<T>() where T : struct, IEvent
        {
            int n = 0;
            foreach (var e in Log) if (e is T) n++;
            return n;
        }
    }

    /// <summary>Trivial <see cref="IRunTarget"/> stand-in.</summary>
    internal sealed class TestTarget : IRunTarget
    {
        public string RunTargetId { get; }
        public TestTarget(string id) { RunTargetId = id; }
    }

    /// <summary>Hand-rolled <see cref="IRunSource"/> with mutable fields for setup convenience.</summary>
    internal sealed class TestSource : IRunSource
    {
        public TelemetryState    Telemetry       { get; set; } = TelemetryState.Empty;
        public WorldEcologyState Ecology         { get; set; } = WorldEcologyState.Empty;
        public RunBossMemory     BossMemory      { get; set; } = RunBossMemory.Empty;
        public string            WeaponProfileId { get; set; } = "default";
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>>
                                 NpcAffinities   { get; set; }
                                     = new Dictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.Ordinal);
        public WorldDelta        World           { get; set; } = WorldDelta.Empty;
        public RunBossEcho       BossEcho        { get; set; } = RunBossEcho.Empty;
        public int               BossesDefeated  { get; set; }
        public long              TimeTicks       { get; set; }
    }

    internal static class Fixtures
    {
        public static EndingCondition Condition(long ticks = 100L, int defeated = 3)
            => new EndingCondition("boss.final", defeated, ticks);

        public static TestSource SourceWithEcology(int kills, int mined, int npcKills, int blocks)
        {
            return new TestSource
            {
                Ecology = new WorldEcologyState(kills, mined, npcKills, blocks),
            };
        }
    }
}
