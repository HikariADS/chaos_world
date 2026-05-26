using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// Pure functions over <see cref="EcologyProfile"/> +
    /// <see cref="EcologyKind"/> + count:
    ///
    ///   <code>
    ///     modifier = Neutral
    ///     for each rule in profile.RulesByKind[kind] (ascending threshold):
    ///         if count &gt;= rule.Threshold:
    ///             modifier = modifier.Combine(rule.Effect)
    ///     return modifier.ClampedToDefaultBounds()
    ///   </code>
    ///
    /// Effects stack additively — crossing successive thresholds applies
    /// more pressure on top of the previous tier. Final bounds are
    /// enforced inside <see cref="EcologyModifier.ClampedToDefaultBounds"/>
    /// so consumers always see sane percentages.
    ///
    /// All math is integer-only and deterministic; no <c>System.Random</c>,
    /// no AI, no learning. Same inputs → same modifier on every platform.
    /// The resolver is stateless: a single instance can be shared, or
    /// callers can construct a fresh one per evaluation.
    /// </summary>
    public sealed class EcologyResolver
    {
        /// <summary>
        /// Resolve the cumulative <see cref="EcologyModifier"/> for the
        /// supplied (<paramref name="kind"/>, <paramref name="count"/>).
        /// <paramref name="count"/> is supplied by the caller and is
        /// agnostic to whether it represents a per-id figure or an
        /// aggregate — the resolver only compares it to thresholds.
        /// </summary>
        public EcologyModifier Resolve(EcologyProfile profile, EcologyKind kind, long count)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (count   < 0L)    throw new ArgumentOutOfRangeException(nameof(count), "count must be non-negative");

            IReadOnlyList<EcologyRule> rules = profile.RulesByKind[kind];

            var modifier = EcologyModifier.Neutral;
            for (int i = 0; i < rules.Count; i++)
            {
                var r = rules[i];
                if (count < r.Threshold)
                {
                    // Rules are stored ascending — once a threshold is
                    // unmet, every later rule will also be unmet. Break.
                    break;
                }
                modifier = modifier.Combine(r.Effect);
            }

            return modifier.ClampedToDefaultBounds();
        }
    }
}
