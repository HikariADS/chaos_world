namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// The four ecology event streams the world tracks. Each one is a
    /// monotonically-growing counter keyed by a category id (the
    /// "same-monster" / "same-ore" requirement).
    ///
    /// These mirror the four aggregate fields on
    /// <see cref="Data.Runtime.WorldEcologyState"/>: <c>KillCount</c>,
    /// <c>ResourceMined</c>, <c>NpcKilled</c>, <c>BlocksPlaced</c>. The
    /// Ecology runtime keeps per-id breakdowns internally; the Data
    /// state stores only aggregates.
    /// </summary>
    public enum EcologyKind
    {
        /// <summary>A monster of some category was killed.</summary>
        MonsterKilled = 0,

        /// <summary>A resource node of some category was mined out.</summary>
        ResourceMined = 1,

        /// <summary>An NPC was killed (category id = npc archetype).</summary>
        NpcKilled = 2,

        /// <summary>A block was placed (category id = block / region tag).</summary>
        BlocksPlaced = 3,
    }
}
