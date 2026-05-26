using System;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Normalized "shape" of how a player played, distilled into five
    /// behavior axes that line up 1:1 with the five counters on
    /// <see cref="BossMemory"/>:
    ///
    ///   Aggression ↔ DamageDealt
    ///   Defense    ↔ DamageTaken
    ///   Magic      ↔ MagicDealt
    ///   Counter    ↔ Parries
    ///   Mobility   ↔ DashCount
    ///
    /// Each field is a non-negative integer percentage. The sum is
    /// either <c>0</c> (the <see cref="Neutral"/> profile — no
    /// recorded play history) or exactly <c>100</c> (normalized via
    /// <see cref="BossMemory.Normalize"/>). Any other state is
    /// rejected by the constructor — callers can't accidentally hand
    /// the resolver an unnormalized adaptation.
    ///
    /// The struct is **immutable** and pure-data; downstream consumers
    /// (<see cref="BossResolver"/>, future Bootstrap mappings to
    /// Weapon's profile catalogue) read it but never reshape it.
    /// </summary>
    [Serializable]
    public readonly struct BossAdaptation : IEquatable<BossAdaptation>
    {
        public readonly int Aggression;
        public readonly int Defense;
        public readonly int Magic;
        public readonly int Counter;
        public readonly int Mobility;

        public BossAdaptation(
            int aggression,
            int defense,
            int magic,
            int counter,
            int mobility)
        {
            if (aggression < 0) throw new ArgumentOutOfRangeException(nameof(aggression), "must be non-negative");
            if (defense    < 0) throw new ArgumentOutOfRangeException(nameof(defense),    "must be non-negative");
            if (magic      < 0) throw new ArgumentOutOfRangeException(nameof(magic),      "must be non-negative");
            if (counter    < 0) throw new ArgumentOutOfRangeException(nameof(counter),    "must be non-negative");
            if (mobility   < 0) throw new ArgumentOutOfRangeException(nameof(mobility),   "must be non-negative");

            int sum = aggression + defense + magic + counter + mobility;
            if (sum != 0 && sum != 100)
                throw new ArgumentException(
                    "BossAdaptation fields must sum to 0 (neutral) or 100 (normalized); got " + sum,
                    nameof(aggression));

            Aggression = aggression;
            Defense    = defense;
            Magic      = magic;
            Counter    = counter;
            Mobility   = mobility;
        }

        /// <summary>The zero adaptation — returned when there is no play history to normalize.</summary>
        public static readonly BossAdaptation Neutral = default;

        public int Total       => Aggression + Defense + Magic + Counter + Mobility;
        public bool IsNeutral  => Total == 0;
        public bool IsNormalized => Total == 100;

        public bool Equals(BossAdaptation other)
            => Aggression == other.Aggression &&
               Defense    == other.Defense    &&
               Magic      == other.Magic      &&
               Counter    == other.Counter    &&
               Mobility   == other.Mobility;

        public override bool Equals(object obj) => obj is BossAdaptation o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Aggression;
                h = (h * 397) ^ Defense;
                h = (h * 397) ^ Magic;
                h = (h * 397) ^ Counter;
                h = (h * 397) ^ Mobility;
                return h;
            }
        }

        public override string ToString()
            => "Adaptation(ag=" + Aggression +
               ", de=" + Defense +
               ", mg=" + Magic +
               ", co=" + Counter +
               ", mo=" + Mobility + ")";
    }
}
