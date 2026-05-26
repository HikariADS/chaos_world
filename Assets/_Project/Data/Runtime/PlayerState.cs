using System;
using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// Aggregate runtime state for the player.
    ///
    /// Position / Health / Checkpoint are value structs; Inventory and Skills
    /// are full state classes composed in. All sub-states are immutable; any
    /// "change" produces a fresh <see cref="PlayerState"/>. Schema versioning
    /// lives in the Save module.
    /// </summary>
    [Serializable]
    public sealed class PlayerState
    {
        public Position2D      Position   { get; }
        public HealthState     Health     { get; }
        public CheckpointState Checkpoint { get; }
        public InventoryState  Inventory  { get; }
        public SkillState      Skills     { get; }

        public PlayerState(
            Position2D       position   = default,
            HealthState      health     = default,
            CheckpointState  checkpoint = default,
            InventoryState   inventory  = null,
            SkillState       skills     = null)
        {
            Position   = position;
            Health     = health;
            Checkpoint = checkpoint;
            Inventory  = inventory ?? InventoryState.Empty;
            Skills     = skills    ?? SkillState.Empty;
        }

        public static readonly PlayerState Empty = new PlayerState();

        public PlayerState With(
            Position2D?      position   = null,
            HealthState?     health     = null,
            CheckpointState? checkpoint = null,
            InventoryState   inventory  = null,
            SkillState       skills     = null)
            => new PlayerState(
                position   ?? Position,
                health     ?? Health,
                checkpoint ?? Checkpoint,
                inventory  ?? Inventory,
                skills     ?? Skills);

        public override string ToString()
            => "Player(pos=" + Position + ", hp=" + Health +
               ", checkpoint=" + Checkpoint + ", " + Inventory + ", " + Skills + ")";
    }
}
