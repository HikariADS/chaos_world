using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Ending.Events
{
    /// <summary>
    /// Published whenever <see cref="EndingRuntime.GenerateSummary"/>
    /// successfully produces a <see cref="RunSummary"/>. The full
    /// summary travels with the event so subscribers (Bootstrap, then
    /// archival / UI) don't have to round-trip back to the runtime.
    /// </summary>
    public readonly struct RunCompleted : IEvent
    {
        public readonly RunSummary Summary;

        public RunCompleted(RunSummary summary)
        {
            Summary = summary;
        }
    }
}
