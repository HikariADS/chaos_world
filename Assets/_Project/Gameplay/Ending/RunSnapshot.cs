using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Read-only view of <see cref="EndingRuntime"/> state at a point
    /// in time — current portal, whether the run is locked, and how
    /// many summaries have been archived. Equivalent role to
    /// <c>NpcSnapshot</c> and <c>BossSnapshot</c>: a defensive view for
    /// tests and tooling.
    /// </summary>
    [Serializable]
    public readonly struct RunSnapshot : IEquatable<RunSnapshot>
    {
        public readonly EndingPortal Portal;
        public readonly bool         RunLocked;
        public readonly int          ArchivedCount;
        public readonly long         TimestampTicks;

        public RunSnapshot(EndingPortal portal, bool runLocked, int archivedCount, long timestampTicks)
        {
            if (archivedCount < 0) throw new ArgumentOutOfRangeException(nameof(archivedCount), "must be non-negative");
            Portal         = portal;
            RunLocked      = runLocked;
            ArchivedCount  = archivedCount;
            TimestampTicks = timestampTicks;
        }

        public bool PortalSpawned => Portal.IsSpawned;
        public bool PortalEntered => Portal.Entered;

        public bool Equals(RunSnapshot other)
            => Portal.Equals(other.Portal) &&
               RunLocked      == other.RunLocked &&
               ArchivedCount  == other.ArchivedCount &&
               TimestampTicks == other.TimestampTicks;

        public override bool Equals(object obj) => obj is RunSnapshot s && Equals(s);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Portal.GetHashCode();
                h = (h * 397) ^ (RunLocked ? 1 : 0);
                h = (h * 397) ^ ArchivedCount;
                h = (h * 397) ^ TimestampTicks.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "RunSnapshot(" + Portal + ", locked=" + RunLocked + ", archived=" + ArchivedCount + ")";
    }
}
