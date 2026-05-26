using System;

namespace ChaosWorld.Data.Runtime.Common
{
    /// <summary>
    /// Current + maximum HP. Immutable.
    /// </summary>
    [Serializable]
    public readonly struct HealthState : IEquatable<HealthState>
    {
        public readonly int Current;
        public readonly int Maximum;

        public HealthState(int current, int maximum)
        {
            if (maximum < 0) maximum = 0;
            if (current < 0) current = 0;
            if (current > maximum) current = maximum;
            Current = current;
            Maximum = maximum;
        }

        public bool IsAlive => Current > 0;
        public float Ratio  => Maximum > 0 ? (float)Current / Maximum : 0f;

        public static readonly HealthState Empty = default;
        public static HealthState Full(int maximum) => new HealthState(maximum, maximum);

        public HealthState WithCurrent(int newCurrent) => new HealthState(newCurrent, Maximum);
        public HealthState WithMaximum(int newMaximum) => new HealthState(Current, newMaximum);

        public bool Equals(HealthState other) => Current == other.Current && Maximum == other.Maximum;
        public override bool Equals(object obj) => obj is HealthState h && Equals(h);
        public override int GetHashCode() => unchecked((Current * 397) ^ Maximum);

        public override string ToString() => Current + "/" + Maximum;
    }
}
