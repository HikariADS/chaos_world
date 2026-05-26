using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Ending.Events
{
    /// <summary>
    /// Published every time <see cref="EndingRuntime.Archive"/> appends
    /// a new <see cref="RunSummary"/>. <see cref="ArchivedIndex"/> is
    /// the position in <see cref="RunArchive.Entries"/>, monotonically
    /// increasing.
    /// </summary>
    public readonly struct ArchiveCreated : IEvent
    {
        public readonly int        ArchivedIndex;
        public readonly RunSummary Summary;
        public readonly long       ArchivedAtTicks;

        public ArchiveCreated(int archivedIndex, RunSummary summary, long archivedAtTicks)
        {
            ArchivedIndex   = archivedIndex;
            Summary         = summary;
            ArchivedAtTicks = archivedAtTicks;
        }
    }
}
