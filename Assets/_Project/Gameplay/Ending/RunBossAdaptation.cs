using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Local shadow of <c>Boss.BossAdaptation</c> — the normalized
    /// player-behaviour profile produced by <c>Boss.BossMemory.Normalize()</c>.
    /// Five non-negative integer percentages summing to either 0
    /// (neutral) or 100.
    ///
    /// Lives here because the Ending module is forbidden from
    /// referencing the Boss sibling. Bootstrap, which has visibility
    /// into both modules, is responsible for projecting
    /// <c>Boss.BossAdaptation → RunBossAdaptation</c> at the boundary.
    /// </summary>
    [Serializable]
    public readonly struct RunBossAdaptation : IEquatable<RunBossAdaptation>
    {
        public readonly int Aggression;
        public readonly int Defense;
        public readonly int Magic;
        public readonly int Counter;
        public readonly int Mobility;

        public RunBossAdaptation(int aggression, int defense, int magic, int counter, int mobility)
        {
            if (aggression < 0) throw new ArgumentOutOfRangeException(nameof(aggression), "must be non-negative");
            if (defense    < 0) throw new ArgumentOutOfRangeException(nameof(defense),    "must be non-negative");
            if (magic      < 0) throw new ArgumentOutOfRangeException(nameof(magic),      "must be non-negative");
            if (counter    < 0) throw new ArgumentOutOfRangeException(nameof(counter),    "must be non-negative");
            if (mobility   < 0) throw new ArgumentOutOfRangeException(nameof(mobility),   "must be non-negative");

            int sum = aggression + defense + magic + counter + mobility;
            if (sum != 0 && sum != 100)
                throw new ArgumentException(
                    "RunBossAdaptation components must sum to 0 (neutral) or 100; got " + sum);

            Aggression = aggression;
            Defense    = defense;
            Magic      = magic;
            Counter    = counter;
            Mobility   = mobility;
        }

        public static readonly RunBossAdaptation Neutral = default;

        public int Total => Aggression + Defense + Magic + Counter + Mobility;
        public bool IsNeutral => Total == 0;

        public bool Equals(RunBossAdaptation other)
            => Aggression == other.Aggression &&
               Defense    == other.Defense    &&
               Magic      == other.Magic      &&
               Counter    == other.Counter   &&
               Mobility   == other.Mobility;

        public override bool Equals(object obj) => obj is RunBossAdaptation a && Equals(a);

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
            => "Adaptation(agg=" + Aggression + ", def=" + Defense +
               ", mag=" + Magic + ", cnt=" + Counter + ", mob=" + Mobility + ")";
    }
}
