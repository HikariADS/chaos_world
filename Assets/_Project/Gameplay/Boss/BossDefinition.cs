using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Immutable authored description of a single boss: name, base health
    /// budget, ordered phase list, and the behavior catalogue those
    /// phases point at. Definitions are always *authored* — there is no
    /// telemetry-driven generator for full <see cref="BossDefinition"/>s
    /// in the Boss module. (<see cref="BossResolver.GenerateEchoBoss"/>
    /// returns a single <see cref="BossBehavior"/>, not a definition.)
    ///
    /// Construction enforces three invariants:
    ///   - At least one phase exists.
    ///   - <see cref="Phases"/> is strictly descending by
    ///     <see cref="BossPhase.HealthThresholdPercent"/>. Phase 0 is the
    ///     opener (highest threshold), the final element triggers at the
    ///     lowest bracket.
    ///   - Every <see cref="BossPhase.BehaviorId"/> resolves into the
    ///     <see cref="Behaviors"/> dictionary; orphan references throw.
    /// </summary>
    public sealed class BossDefinition
    {
        public string                            Id            { get; }
        public string                            DisplayName   { get; }
        public int                               BaseMaxHealth { get; }
        public IReadOnlyList<BossPhase>          Phases        { get; }
        public IReadOnlyDictionary<string,
                                   BossBehavior> Behaviors     { get; }

        public BossDefinition(
            string                   id,
            string                   displayName,
            int                      baseMaxHealth,
            IList<BossPhase>         phases,
            IList<BossBehavior>      behaviors)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id required", nameof(id));
            if (baseMaxHealth <= 0) throw new ArgumentOutOfRangeException(nameof(baseMaxHealth), "must be positive");
            if (phases    == null || phases.Count    == 0) throw new ArgumentException("at least one phase required",    nameof(phases));
            if (behaviors == null || behaviors.Count == 0) throw new ArgumentException("at least one behavior required", nameof(behaviors));

            var behaviorMap = new Dictionary<string, BossBehavior>(StringComparer.Ordinal);
            foreach (var b in behaviors)
            {
                if (b == null) throw new ArgumentException("null behavior", nameof(behaviors));
                if (behaviorMap.ContainsKey(b.Id))
                    throw new ArgumentException("duplicate behavior id '" + b.Id + "'", nameof(behaviors));
                behaviorMap[b.Id] = b;
            }

            var phaseSnapshot = new BossPhase[phases.Count];
            int prevThreshold = int.MaxValue;
            for (int i = 0; i < phases.Count; i++)
            {
                var p = phases[i];
                if (p == null) throw new ArgumentException("null phase", nameof(phases));
                if (!behaviorMap.ContainsKey(p.BehaviorId))
                    throw new ArgumentException(
                        "phase '" + p.Id + "' references unknown behavior '" + p.BehaviorId + "'",
                        nameof(phases));
                if (p.HealthThresholdPercent >= prevThreshold)
                    throw new ArgumentException(
                        "phases must be strictly descending in HealthThresholdPercent " +
                        "(phase '" + p.Id + "' at " + p.HealthThresholdPercent +
                        " >= previous " + prevThreshold + ")",
                        nameof(phases));
                prevThreshold      = p.HealthThresholdPercent;
                phaseSnapshot[i]   = p;
            }

            Id            = id;
            DisplayName   = displayName ?? id;
            BaseMaxHealth = baseMaxHealth;
            Phases        = phaseSnapshot;
            Behaviors     = behaviorMap;
        }

        /// <summary>Look up a behavior by Id; throws on miss (constructor already validated linkage).</summary>
        public BossBehavior GetBehavior(string behaviorId)
        {
            if (behaviorId == null) throw new ArgumentNullException(nameof(behaviorId));
            if (!Behaviors.TryGetValue(behaviorId, out var b))
                throw new KeyNotFoundException("unknown behavior '" + behaviorId + "'");
            return b;
        }

        public override string ToString()
            => "BossDef(" + Id + " hp=" + BaseMaxHealth +
               " phases=" + Phases.Count +
               " behaviors=" + Behaviors.Count + ")";
    }
}
