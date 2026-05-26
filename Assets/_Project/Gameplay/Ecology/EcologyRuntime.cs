using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Gameplay.Ecology.Events;

namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// Façade for the Ecology module. Owns the runtime's per-id
    /// pressure dictionaries, exposes <see cref="Record"/> /
    /// <see cref="Evaluate"/> / <see cref="EvaluateGlobal"/> /
    /// <see cref="Snapshot"/>, and optionally publishes
    /// <see cref="EcologyRecorded"/> events via an injected
    /// <see cref="IEventBus"/>.
    ///
    /// What it does <em>not</em> do:
    ///   • <strong>No save.</strong> The runtime never reads or writes
    ///     <c>Infrastructure.Save</c>. Bootstrap may seed initial
    ///     aggregate counters from <see cref="Data.Runtime.WorldEcologyState"/>
    ///     via repeated <see cref="Record"/> calls at startup, but the
    ///     module itself owns no persistence.
    ///   • <strong>No recovery.</strong> Counts only grow; negative
    ///     amounts on <see cref="Record"/> throw. The world remembers
    ///     forever.
    ///   • <strong>No AI / no ML.</strong> The resolver is pure integer
    ///     math against an authored ruleset.
    ///   • <strong>No UI.</strong> No <c>Presentation</c> dependency.
    ///   • <strong>No player stats.</strong> Ecology never reads or
    ///     touches <c>PlayerState</c>, <c>WeaponState</c>, etc. — its
    ///     inputs are world events keyed by category id, not player
    ///     attributes.
    ///   • <strong>No sibling references.</strong> Combat / Weapon /
    ///     World / Boss types are unreachable from here; producer
    ///     adapters cross the boundary via <see cref="IEcologySource"/>
    ///     (a Bootstrap-implemented interface that exposes only a
    ///     <c>string CategoryId</c>).
    /// </summary>
    public sealed class EcologyRuntime
    {
        private readonly EcologyProfile  _profile;
        private readonly EcologyResolver _resolver;
        private readonly IEventBus       _bus;     // nullable: optional

        private readonly Dictionary<string, long> _monsters     = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _ores         = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _npcs         = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _blocks       = new Dictionary<string, long>(StringComparer.Ordinal);

        // Aggregate running totals — kept hot to avoid summing dictionary
        // values on every Evaluate / Telemetry read.
        private long _aggMonsters;
        private long _aggOres;
        private long _aggNpcs;
        private long _aggBlocks;

        /// <summary>
        /// Construct a runtime with an authored profile. The event bus
        /// is optional: omit it to run silent (headless tests,
        /// pre-Bootstrap warm-up). If the profile is null, the canonical
        /// <see cref="EcologyProfile.Default"/> is used.
        /// </summary>
        public EcologyRuntime(EcologyProfile profile = null, EcologyResolver resolver = null, IEventBus bus = null)
        {
            _profile  = profile  ?? EcologyProfile.Default();
            _resolver = resolver ?? new EcologyResolver();
            _bus      = bus; // may be null; checked at publish-site
        }

        public EcologyProfile  Profile  => _profile;
        public EcologyResolver Resolver => _resolver;

        /// <summary>Live aggregate <see cref="EcologyTelemetry"/> — computed in O(1).</summary>
        public EcologyTelemetry Telemetry
            => new EcologyTelemetry(_aggMonsters, _aggOres, _aggNpcs, _aggBlocks);

        // -----------------------------------------------------------------
        // Record
        // -----------------------------------------------------------------

        /// <summary>
        /// Accumulate <paramref name="amount"/> pressure for
        /// (<paramref name="kind"/>, <paramref name="categoryId"/>) and
        /// publish an <see cref="EcologyRecorded"/> event if a bus was
        /// provided. <paramref name="amount"/> must be non-negative —
        /// the world only remembers ("no recovery").
        /// </summary>
        public void Record(EcologyKind kind, string categoryId, long amount, long timestampTicks)
        {
            if (string.IsNullOrEmpty(categoryId))
                throw new ArgumentException("categoryId required (use a sentinel like \"*\" for aggregate events)", nameof(categoryId));
            if (amount < 0L)
                throw new ArgumentOutOfRangeException(nameof(amount), "ecology pressure only grows; recovery is disabled");
            if (amount == 0L) return;

            Dictionary<string, long> map = MapFor(kind);
            long previous = map.TryGetValue(categoryId, out var v) ? v : 0L;
            long updated  = previous + amount;
            map[categoryId] = updated;

            // Aggregate hot total update.
            switch (kind)
            {
                case EcologyKind.MonsterKilled: _aggMonsters += amount; break;
                case EcologyKind.ResourceMined: _aggOres     += amount; break;
                case EcologyKind.NpcKilled:     _aggNpcs     += amount; break;
                case EcologyKind.BlocksPlaced:  _aggBlocks   += amount; break;
            }

            if (_bus != null)
            {
                _bus.Publish(new EcologyRecorded(
                    kind:           kind,
                    categoryId:     categoryId,
                    amount:         amount,
                    runningTotal:   updated,
                    timestampTicks: timestampTicks));
            }
        }

        /// <summary>
        /// <see cref="IEcologySource"/> overload — pulls the
        /// <see cref="IEcologySource.CategoryId"/> off the source and
        /// forwards to the string overload. Lets Combat/World adapters
        /// hand a "self-describing" object across the sibling boundary
        /// without dragging their concrete type along.
        /// </summary>
        public void Record(EcologyKind kind, IEcologySource source, long amount, long timestampTicks)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            Record(kind, source.CategoryId, amount, timestampTicks);
        }

        // -----------------------------------------------------------------
        // Evaluate
        // -----------------------------------------------------------------

        /// <summary>
        /// Resolve the current modifier for a specific
        /// (<paramref name="kind"/>, <paramref name="categoryId"/>) pair —
        /// the "kill many <em>same</em> monster" / "mine many <em>same</em>
        /// ore" path. Reads the per-id count and runs it through the
        /// resolver against the profile's rules for that kind.
        /// </summary>
        public EcologyModifier Evaluate(EcologyKind kind, string categoryId)
        {
            if (string.IsNullOrEmpty(categoryId))
                throw new ArgumentException("categoryId required", nameof(categoryId));

            long count = MapFor(kind).TryGetValue(categoryId, out var v) ? v : 0L;
            return _resolver.Resolve(_profile, kind, count);
        }

        /// <summary>
        /// Resolve the current modifier against the <em>aggregate</em>
        /// count for <paramref name="kind"/> (sum across all category
        /// ids). Used for "kill many npc → lower appearance" and
        /// "place many blocks → more structures" — both effects that
        /// the spec phrases without "same".
        /// </summary>
        public EcologyModifier EvaluateGlobal(EcologyKind kind)
        {
            long count = AggregateFor(kind);
            return _resolver.Resolve(_profile, kind, count);
        }

        // -----------------------------------------------------------------
        // Snapshot
        // -----------------------------------------------------------------

        /// <summary>
        /// Defensive deep-copy of the per-id maps at the supplied
        /// timestamp. Callers can keep the snapshot indefinitely; the
        /// runtime continues mutating its own state independently.
        /// </summary>
        public EcologySnapshot Snapshot(long timestampTicks)
        {
            return new EcologySnapshot(
                aggregate:      Telemetry,
                monsterKills:   Copy(_monsters),
                resourceMined:  Copy(_ores),
                npcKills:       Copy(_npcs),
                blocksPlaced:   Copy(_blocks),
                timestampTicks: timestampTicks);
        }

        // -----------------------------------------------------------------

        private Dictionary<string, long> MapFor(EcologyKind kind)
        {
            switch (kind)
            {
                case EcologyKind.MonsterKilled: return _monsters;
                case EcologyKind.ResourceMined: return _ores;
                case EcologyKind.NpcKilled:     return _npcs;
                case EcologyKind.BlocksPlaced:  return _blocks;
                default:                        throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private long AggregateFor(EcologyKind kind)
        {
            switch (kind)
            {
                case EcologyKind.MonsterKilled: return _aggMonsters;
                case EcologyKind.ResourceMined: return _aggOres;
                case EcologyKind.NpcKilled:     return _aggNpcs;
                case EcologyKind.BlocksPlaced:  return _aggBlocks;
                default:                        throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static IReadOnlyDictionary<string, long> Copy(Dictionary<string, long> src)
        {
            var dst = new Dictionary<string, long>(src.Count, StringComparer.Ordinal);
            foreach (var kv in src) dst[kv.Key] = kv.Value;
            return dst;
        }
    }
}
