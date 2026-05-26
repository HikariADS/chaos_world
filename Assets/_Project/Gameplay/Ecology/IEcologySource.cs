namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// A producer of ecology events. Bootstrap-side adapters implement
    /// this interface to give the Ecology runtime a stable
    /// <strong>category id</strong> for whatever they emit:
    ///
    ///   • A combat enemy: <see cref="CategoryId"/> = the monster archetype
    ///     id (e.g. <c>"wolf"</c>), driving <see cref="EcologyKind.MonsterKilled"/>.
    ///   • A resource node: <see cref="CategoryId"/> = the ore id
    ///     (e.g. <c>"iron_ore"</c>), driving <see cref="EcologyKind.ResourceMined"/>.
    ///   • An NPC: <see cref="CategoryId"/> = the NPC archetype id,
    ///     driving <see cref="EcologyKind.NpcKilled"/>.
    ///   • A placed block: <see cref="CategoryId"/> = the block / region
    ///     tag, driving <see cref="EcologyKind.BlocksPlaced"/>.
    ///
    /// Critically, the interface only carries identity — never a
    /// reference to a sibling-module type. Combat's "enemy" object can
    /// implement <see cref="IEcologySource"/> as a thin adapter without
    /// Gameplay.Ecology gaining a dependency on Gameplay.Combat (which
    /// would break the sibling rule).
    ///
    /// The (<see cref="EcologyKind"/>, amount) pair is supplied
    /// separately when the source is handed to
    /// <see cref="EcologyRuntime.Record(EcologyKind, IEcologySource, long, long)"/>;
    /// a single source can therefore feed more than one kind if needed
    /// (e.g. a "treasure NPC" both raises <c>NpcKilled</c> and emits a
    /// resource event).
    /// </summary>
    public interface IEcologySource
    {
        /// <summary>
        /// Stable category id under which this source's events are
        /// aggregated. Must be non-null, non-empty, and the same string
        /// for every instance of the same conceptual category.
        /// </summary>
        string CategoryId { get; }
    }
}
