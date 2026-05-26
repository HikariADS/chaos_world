using System;

namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// One declarative tier of an ecology effect:
    ///
    ///   <em>WHEN count(<see cref="Kind"/>) ≥ <see cref="Threshold"/>,
    ///   THEN combine <see cref="Effect"/> into the running modifier.</em>
    ///
    /// The rule is agnostic about whether <c>count</c> is a per-id count
    /// (e.g. "how many wolves were killed") or an aggregate ("how many
    /// NPCs were killed in total") — that decision is made by the caller
    /// of <see cref="EcologyResolver.Resolve"/>. The rule just compares a
    /// threshold to a long.
    ///
    /// Effects are additive deltas, not absolute readings. Multiple rules
    /// of the same Kind can fire in sequence as the player crosses
    /// successive thresholds; their effects stack via integer addition,
    /// then get clamped via <see cref="EcologyModifier.ClampedToDefaultBounds"/>
    /// inside the resolver.
    /// </summary>
    [Serializable]
    public readonly struct EcologyRule : IEquatable<EcologyRule>
    {
        public readonly EcologyKind     Kind;
        public readonly long            Threshold;
        public readonly EcologyModifier Effect;

        public EcologyRule(EcologyKind kind, long threshold, in EcologyModifier effect)
        {
            if (threshold < 0L) throw new ArgumentOutOfRangeException(nameof(threshold), "threshold must be non-negative");
            Kind      = kind;
            Threshold = threshold;
            Effect    = effect;
        }

        public bool Equals(EcologyRule other)
            => Kind == other.Kind && Threshold == other.Threshold && Effect.Equals(other.Effect);

        public override bool Equals(object obj) => obj is EcologyRule o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = (int)Kind;
                h = (h * 397) ^ Threshold.GetHashCode();
                h = (h * 397) ^ Effect.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "Rule(" + Kind + " ≥ " + Threshold + " → " + Effect + ")";
    }
}
