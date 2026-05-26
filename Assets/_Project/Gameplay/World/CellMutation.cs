using System;

namespace ChaosWorld.Gameplay.World
{
    /// <summary>
    /// A single recorded mutation of a chunk cell.
    ///
    /// <see cref="OldBlock"/> captures the value at the time of the
    /// <em>first</em> mutation of this cell (so it represents the pristine
    /// state inherited from the generator). <see cref="NewBlock"/> is the
    /// latest value, and <see cref="Timestamp"/> is the world-clock tick
    /// at which that latest value was set. This invariant is enforced by
    /// <see cref="ChunkDelta.Set"/>.
    /// </summary>
    [Serializable]
    public readonly struct CellMutation : IEquatable<CellMutation>
    {
        public readonly Block OldBlock;
        public readonly Block NewBlock;
        public readonly long  Timestamp;

        public CellMutation(Block oldBlock, Block newBlock, long timestamp)
        {
            OldBlock  = oldBlock;
            NewBlock  = newBlock;
            Timestamp = timestamp;
        }

        public bool Equals(CellMutation other)
            => OldBlock.Equals(other.OldBlock)
               && NewBlock.Equals(other.NewBlock)
               && Timestamp == other.Timestamp;

        public override bool Equals(object obj) => obj is CellMutation m && Equals(m);
        public override int GetHashCode()
        {
            unchecked
            {
                int h = OldBlock.GetHashCode();
                h = (h * 397) ^ NewBlock.GetHashCode();
                h = (h * 397) ^ Timestamp.GetHashCode();
                return h;
            }
        }
        public static bool operator ==(CellMutation a, CellMutation b) => a.Equals(b);
        public static bool operator !=(CellMutation a, CellMutation b) => !a.Equals(b);

        public override string ToString()
            => OldBlock + " → " + NewBlock + " @t=" + Timestamp;
    }
}
