using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// The authored ecology ruleset: a named bundle of
    /// <see cref="EcologyRule"/>s, indexed by <see cref="EcologyKind"/>
    /// so the resolver can iterate the right subset without scanning
    /// everything on every <c>Evaluate</c>.
    ///
    /// Profiles are immutable once constructed. Rules within a kind are
    /// stored in ascending <see cref="EcologyRule.Threshold"/> order so
    /// iteration is the same as crossing thresholds — making the
    /// behavior deterministic and trivially auditable.
    ///
    /// The Boss / Weapon modules ship "Default*" static factories on
    /// their resolvers; we put the same convenience here:
    /// <see cref="Default"/> returns a canonical ruleset wired to the
    /// four spec effects.
    /// </summary>
    public sealed class EcologyProfile
    {
        public string Id { get; }

        /// <summary>All authored rules in the order they were declared.</summary>
        public IReadOnlyList<EcologyRule> Rules { get; }

        /// <summary>
        /// Rules grouped by <see cref="EcologyKind"/> and sorted by ascending
        /// threshold. Empty list (not null) for kinds with no authored rules.
        /// </summary>
        public IReadOnlyDictionary<EcologyKind, IReadOnlyList<EcologyRule>> RulesByKind { get; }

        public EcologyProfile(string id, IReadOnlyList<EcologyRule> rules)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException("id required", nameof(id));
            if (rules == null)             throw new ArgumentNullException(nameof(rules));

            Id = id;

            // Defensive copy; the caller's list is never aliased.
            var copy = new List<EcologyRule>(rules.Count);
            for (int i = 0; i < rules.Count; i++) copy.Add(rules[i]);
            Rules = copy;

            // Group by kind, sort each group ascending by threshold.
            var byKind = new Dictionary<EcologyKind, IReadOnlyList<EcologyRule>>();
            foreach (EcologyKind k in Enum.GetValues(typeof(EcologyKind)))
            {
                var bucket = new List<EcologyRule>();
                for (int i = 0; i < copy.Count; i++)
                    if (copy[i].Kind == k) bucket.Add(copy[i]);

                bucket.Sort((a, b) => a.Threshold.CompareTo(b.Threshold));
                byKind[k] = bucket;
            }
            RulesByKind = byKind;
        }

        /// <summary>
        /// Canonical ecology ruleset for the four spec effects. All values
        /// are integer percentages; effects stack additively as the player
        /// crosses each threshold.
        ///
        ///   <strong>MonsterKilled</strong> (per-id):
        ///     ≥10    → -10% spawn, +5% strength
        ///     ≥50    → -20% spawn, +10% strength
        ///     ≥200   → -30% spawn, +20% strength
        ///
        ///   <strong>ResourceMined</strong> (per-id):
        ///     ≥50    → -10% density
        ///     ≥200   → -20% density
        ///     ≥500   → -30% density
        ///
        ///   <strong>NpcKilled</strong> (aggregate):
        ///     ≥5     → -20% npc appearance
        ///     ≥20    → -40% npc appearance
        ///     ≥50    → -60% npc appearance
        ///
        ///   <strong>BlocksPlaced</strong> (aggregate):
        ///     ≥100   → +10% structure chance
        ///     ≥500   → +25% structure chance
        ///     ≥2000  → +50% structure chance
        /// </summary>
        public static EcologyProfile Default()
        {
            EcologyModifier mDelta(int spawn = 0, int strength = 0, int density = 0, int npc = 0, int structure = 0)
                => new EcologyModifier(spawn, strength, density, npc, structure);

            var rules = new List<EcologyRule>
            {
                // Monster pressure: fewer but stronger.
                new EcologyRule(EcologyKind.MonsterKilled, 10L,  mDelta(spawn:  -10, strength:  5)),
                new EcologyRule(EcologyKind.MonsterKilled, 50L,  mDelta(spawn:  -20, strength: 10)),
                new EcologyRule(EcologyKind.MonsterKilled, 200L, mDelta(spawn:  -30, strength: 20)),

                // Ore pressure: density falls.
                new EcologyRule(EcologyKind.ResourceMined, 50L,  mDelta(density: -10)),
                new EcologyRule(EcologyKind.ResourceMined, 200L, mDelta(density: -20)),
                new EcologyRule(EcologyKind.ResourceMined, 500L, mDelta(density: -30)),

                // NPC pressure: town hides.
                new EcologyRule(EcologyKind.NpcKilled, 5L,  mDelta(npc: -20)),
                new EcologyRule(EcologyKind.NpcKilled, 20L, mDelta(npc: -40)),
                new EcologyRule(EcologyKind.NpcKilled, 50L, mDelta(npc: -60)),

                // Block pressure: more authored structures show up.
                new EcologyRule(EcologyKind.BlocksPlaced, 100L,  mDelta(structure: 10)),
                new EcologyRule(EcologyKind.BlocksPlaced, 500L,  mDelta(structure: 25)),
                new EcologyRule(EcologyKind.BlocksPlaced, 2000L, mDelta(structure: 50)),
            };

            return new EcologyProfile("default", rules);
        }

        public override string ToString() => "Profile(" + Id + ", " + Rules.Count + " rules)";
    }
}
