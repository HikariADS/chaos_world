using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Pure function from a <see cref="WeaponTelemetry"/> snapshot to a
    /// <see cref="WeaponEvolutionProfile"/>, using weighted normalization
    /// over all five behavioral counters.
    ///
    /// Algorithm:
    ///   1. If every counter is zero → return <see cref="DefaultProfile"/>.
    ///   2. Otherwise, for each non-default profile compute a score by
    ///      treating the resolver's per-profile affinity weights as a
    ///      dot product against the raw counters:
    ///          score(p) = Σᵢ counterᵢ × affinityᵢ(p)
    ///      The dominant counter contributes the most, but *every* counter
    ///      contributes — that is the "weighted normalization" the spec
    ///      asks for, in contrast to the old winner-take-all that read
    ///      only the maximum counter.
    ///   3. The profile with the highest score wins. Ties resolve in
    ///      favor of the higher <see cref="WeaponEvolutionProfile.Priority"/>.
    ///   4. If two profiles share both score *and* priority, iteration
    ///      order is the final tie-break — the resolver iterates
    ///      <see cref="Profiles"/> in a fixed order, so the answer is
    ///      always deterministic.
    ///
    /// Affinity weights are an internal catalogue concern; profiles
    /// themselves only carry the four fields they're contracted to (Id,
    /// Modifier, Mechanics, Priority). The weights are tuned so every
    /// non-default row sums to the same total (15), which makes the
    /// uniform-telemetry case a clean Priority-only tie-break.
    /// </summary>
    public sealed class WeaponResolver
    {
        // Indices into AffinityWeights: order matters and is shared with
        // WeaponTelemetry's five counters.
        private const int IxDamageDealt = 0;
        private const int IxDamageTaken = 1;
        private const int IxMagicDealt  = 2;
        private const int IxParries     = 3;
        private const int IxDashCount   = 4;

        private readonly Entry[]                    _entries;
        private readonly WeaponEvolutionProfile     _defaultProfile;
        private readonly IReadOnlyList<WeaponEvolutionProfile> _profilesView;

        public WeaponResolver()
        {
            _defaultProfile = new WeaponEvolutionProfile(
                id:        "default",
                modifier:  WeaponModifier.Identity,
                mechanics: WeaponMechanics.None,
                priority:  0);

            _entries = new[]
            {
                MakeEntry(
                    id:        "berserker",
                    modifier:  new WeaponModifier(damageFlat: 2, damagePercent: 130, rangePercent: 100, cooldownPercent: 100),
                    mechanics: WeaponMechanics.PiercesArmor,
                    priority:  50,
                    weights:   new long[] { 10, 1, 2, 1, 1 }),

                MakeEntry(
                    id:        "bulwark",
                    modifier:  new WeaponModifier(damageFlat: 0, damagePercent:  85, rangePercent:  90, cooldownPercent: 110),
                    mechanics: WeaponMechanics.ExtendsParry,
                    priority:  40,
                    weights:   new long[] { 1, 10, 1, 2, 1 }),

                MakeEntry(
                    id:        "arcane",
                    modifier:  new WeaponModifier(damageFlat: 0, damagePercent: 110, rangePercent: 130, cooldownPercent: 100),
                    mechanics: WeaponMechanics.AoE,
                    priority:  30,
                    weights:   new long[] { 2, 1, 10, 1, 1 }),

                MakeEntry(
                    id:        "counter",
                    modifier:  new WeaponModifier(damageFlat: 1, damagePercent: 115, rangePercent: 100, cooldownPercent:  90),
                    mechanics: WeaponMechanics.ExtendsParry,
                    priority:  20,
                    weights:   new long[] { 1, 2, 1, 10, 1 }),

                MakeEntry(
                    id:        "cyclone",
                    modifier:  new WeaponModifier(damageFlat: 0, damagePercent:  95, rangePercent: 100, cooldownPercent:  80),
                    mechanics: WeaponMechanics.GrantsIframes | WeaponMechanics.DashChain,
                    priority:  10,
                    weights:   new long[] { 1, 1, 2, 1, 10 }),
            };

            var view = new List<WeaponEvolutionProfile>(_entries.Length + 1) { _defaultProfile };
            foreach (var e in _entries) view.Add(e.Profile);
            _profilesView = view;
        }

        /// <summary>Profile returned when every counter is zero.</summary>
        public WeaponEvolutionProfile DefaultProfile => _defaultProfile;

        /// <summary>All profiles in the catalogue, default first.</summary>
        public IReadOnlyList<WeaponEvolutionProfile> Profiles => _profilesView;

        /// <summary>
        /// Resolve the dominant profile for <paramref name="tel"/>.
        /// Deterministic: identical inputs always produce identical output,
        /// and identity of the returned profile is stable across calls
        /// (the catalogue is shared per-resolver-instance).
        /// </summary>
        public WeaponEvolutionProfile Resolve(in WeaponTelemetry tel)
        {
            // Zero-total short-circuit: no behavior → no evolution.
            if (tel.DamageDealt == 0L &&
                tel.DamageTaken == 0L &&
                tel.MagicDealt  == 0L &&
                tel.Parries     == 0L &&
                tel.DashCount   == 0L)
            {
                return _defaultProfile;
            }

            WeaponEvolutionProfile best         = _defaultProfile;
            long                   bestScore    = long.MinValue;
            int                    bestPriority = int.MinValue;

            foreach (var e in _entries)
            {
                long score =
                    tel.DamageDealt * e.Weights[IxDamageDealt] +
                    tel.DamageTaken * e.Weights[IxDamageTaken] +
                    tel.MagicDealt  * e.Weights[IxMagicDealt]  +
                    tel.Parries     * e.Weights[IxParries]     +
                    tel.DashCount   * e.Weights[IxDashCount];

                // Higher score wins; ties go to higher Priority; further
                // ties go to iteration order (the entry seen first stays
                // best, since the comparison uses strict `>`).
                bool wins = score > bestScore ||
                            (score == bestScore && e.Profile.Priority > bestPriority);
                if (wins)
                {
                    best         = e.Profile;
                    bestScore    = score;
                    bestPriority = e.Profile.Priority;
                }
            }

            return best;
        }

        // -----------------------------------------------------------------
        // Catalogue plumbing
        // -----------------------------------------------------------------

        private static Entry MakeEntry(
            string          id,
            WeaponModifier  modifier,
            WeaponMechanics mechanics,
            int             priority,
            long[]          weights)
        {
            if (weights == null || weights.Length != 5)
                throw new ArgumentException("affinity must have 5 weights", nameof(weights));
            return new Entry(new WeaponEvolutionProfile(id, modifier, mechanics, priority), weights);
        }

        private readonly struct Entry
        {
            public readonly WeaponEvolutionProfile Profile;
            public readonly long[]                 Weights;

            public Entry(WeaponEvolutionProfile profile, long[] weights)
            {
                Profile = profile;
                Weights = weights;
            }
        }
    }
}
