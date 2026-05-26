namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Thin identity interface for the entity entering the portal —
    /// typically the player, but the abstraction allows scripted
    /// actors. Exposes only an id; the Ending module does not query
    /// player state, inventory, currency, or HP (those concerns live
    /// elsewhere and the no-coupling rules apply).
    ///
    /// Same pattern as <c>INpcVisitor</c>: a minimal id surface so
    /// other siblings can hand us identity without exposing themselves.
    /// </summary>
    public interface IRunTarget
    {
        /// <summary>Stable identifier (e.g., player save id, "player", a scripted-actor id).</summary>
        string RunTargetId { get; }
    }
}
