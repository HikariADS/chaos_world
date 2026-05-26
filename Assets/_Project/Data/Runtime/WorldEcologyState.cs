using System;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// World-level ecology counters: how the player's actions have reshaped
    /// the world. Pure data. Schema versioning lives in the Save module.
    /// </summary>
    [Serializable]
    public sealed class WorldEcologyState
    {
        public int KillCount     { get; }
        public int ResourceMined { get; }
        public int NpcKilled     { get; }
        public int BlocksPlaced  { get; }

        public WorldEcologyState(
            int killCount     = 0,
            int resourceMined = 0,
            int npcKilled     = 0,
            int blocksPlaced  = 0)
        {
            KillCount     = killCount;
            ResourceMined = resourceMined;
            NpcKilled     = npcKilled;
            BlocksPlaced  = blocksPlaced;
        }

        public static readonly WorldEcologyState Empty = new WorldEcologyState();

        public WorldEcologyState With(
            int? killCount     = null,
            int? resourceMined = null,
            int? npcKilled     = null,
            int? blocksPlaced  = null)
            => new WorldEcologyState(
                killCount     ?? KillCount,
                resourceMined ?? ResourceMined,
                npcKilled     ?? NpcKilled,
                blocksPlaced  ?? BlocksPlaced);

        public override string ToString()
            => "Ecology(kills=" + KillCount + ", mined=" + ResourceMined +
               ", npcs=" + NpcKilled + ", placed=" + BlocksPlaced + ")";
    }
}
