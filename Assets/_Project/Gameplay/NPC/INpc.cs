namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Read-only view of a live (active or despawned) NPC instance.
    /// <see cref="NpcRuntime.Spawn"/> returns this; tests and Bootstrap
    /// can hold references between calls without locking themselves
    /// to the internal mutable state class.
    ///
    /// NPCs do not own combat, HP, AI, or position — they only own
    /// identity, inventory, and offer counters. Anything beyond that
    /// belongs in a different sibling.
    /// </summary>
    public interface INpc
    {
        /// <summary>Stable identifier (== <see cref="NpcDefinition.Id"/> in the one-instance-per-def model).</summary>
        string NpcId { get; }

        NpcDefinition Definition { get; }

        bool IsActive { get; }

        long SpawnedAtTicks { get; }

        /// <summary>How many uses of <paramref name="offerId"/> are left this spawn (0 if not in the catalogue).</summary>
        int RemainingOf(string offerId);
    }
}
