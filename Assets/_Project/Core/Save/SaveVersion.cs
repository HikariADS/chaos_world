using System;

namespace ChaosWorld.Core.Save
{
    /// <summary>
    /// Schema version stamp for a save snapshot. Monotonic, integer-valued.
    /// Migrations increment it.
    /// </summary>
    [Serializable]
    public readonly struct SaveVersion
        : IEquatable<SaveVersion>, IComparable<SaveVersion>
    {
        public readonly int Value;

        public SaveVersion(int value)
        {
            if (value < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(value), "SaveVersion must be >= 1.");
            Value = value;
        }

        /// <summary>Current on-disk schema version produced by this build.</summary>
        public static readonly SaveVersion Current = new SaveVersion(1);

        public bool Equals(SaveVersion other) => Value == other.Value;
        public override bool Equals(object obj) => obj is SaveVersion v && Equals(v);
        public override int GetHashCode() => Value;
        public int CompareTo(SaveVersion other) => Value.CompareTo(other.Value);

        public static bool operator ==(SaveVersion a, SaveVersion b) => a.Value == b.Value;
        public static bool operator !=(SaveVersion a, SaveVersion b) => a.Value != b.Value;
        public static bool operator <(SaveVersion a, SaveVersion b)  => a.Value <  b.Value;
        public static bool operator >(SaveVersion a, SaveVersion b)  => a.Value >  b.Value;
        public static bool operator <=(SaveVersion a, SaveVersion b) => a.Value <= b.Value;
        public static bool operator >=(SaveVersion a, SaveVersion b) => a.Value >= b.Value;

        public override string ToString() => "v" + Value;
    }
}
