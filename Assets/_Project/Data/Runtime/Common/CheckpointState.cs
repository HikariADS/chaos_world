using System;

namespace ChaosWorld.Data.Runtime.Common
{
    /// <summary>
    /// Where the player respawns after death. Immutable.
    /// </summary>
    [Serializable]
    public readonly struct CheckpointState : IEquatable<CheckpointState>
    {
        public readonly string     CheckpointId;
        public readonly Position2D Position;

        public CheckpointState(string checkpointId, Position2D position)
        {
            CheckpointId = checkpointId ?? string.Empty;
            Position     = position;
        }

        public bool HasCheckpoint => !string.IsNullOrEmpty(CheckpointId);

        public static readonly CheckpointState None = default;

        public bool Equals(CheckpointState other)
            => string.Equals(CheckpointId, other.CheckpointId, StringComparison.Ordinal)
               && Position.Equals(other.Position);

        public override bool Equals(object obj) => obj is CheckpointState c && Equals(c);
        public override int GetHashCode()
        {
            unchecked
            {
                var h = CheckpointId == null ? 0 : CheckpointId.GetHashCode();
                return (h * 397) ^ Position.GetHashCode();
            }
        }

        public override string ToString()
            => HasCheckpoint ? CheckpointId + "@" + Position : "(none)";
    }
}
