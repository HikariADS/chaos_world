namespace ChaosWorld.Core.Save
{
    /// <summary>
    /// What caused a save to happen. Recorded in metadata so debug tooling
    /// and analytics can distinguish player-initiated saves from system saves.
    /// </summary>
    public enum SaveTrigger
    {
        Manual          = 0,
        Checkpoint      = 1,
        ApplicationQuit = 2,
    }
}
