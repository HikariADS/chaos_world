using System.Collections.Generic;

namespace ChaosWorld.Core.Save
{
    /// <summary>
    /// Contract that the Save Infrastructure exposes to the rest of the
    /// project. Generic in <typeparamref name="TState"/> so Core does not
    /// need to know about concrete game state types (those live in
    /// ChaosWorld.Data, which Core does not reference).
    ///
    /// Composition is the only allowed wiring path; concrete implementations
    /// (e.g. ChaosWorld.Infrastructure.Save.SaveService) are bound in
    /// Bootstrap.
    /// </summary>
    public interface ISaveService<TState> where TState : class
    {
        /// <summary>True when storage is reachable / writable.</summary>
        bool CanSave { get; }

        /// <summary>Persist <paramref name="state"/> into the given slot.</summary>
        SaveOutcome Save(int slot, TState state, SaveTrigger trigger, string label = null);

        /// <summary>Read the full state of <paramref name="slot"/> if any.</summary>
        LoadOutcome<TState> Load(int slot);

        /// <summary>Read only the metadata of <paramref name="slot"/>. No state allocation.</summary>
        bool TryReadMetadata(int slot, out SaveMetadata metadata);

        /// <summary>Remove a slot (including its backup, if present).</summary>
        bool DeleteSlot(int slot);

        /// <summary>Snapshot of currently-existing slots, ordered by slot index.</summary>
        IReadOnlyList<SaveMetadata> ListSlots();
    }
}
