namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Thin identity interface for the side that <em>interacts</em> with
    /// an NPC — typically the player, but the abstraction allows other
    /// actors (companions, scripted events). The interface intentionally
    /// exposes only <see cref="VisitorId"/>:
    ///
    ///   • The NPC module does not query visitor stats, wallet, or
    ///     inventory — that violates the "no player stats" / "no combat
    ///     ownership" / "no save" rules.
    ///   • Money transfers and player-side inventory effects are handled
    ///     by Bootstrap, which subscribes to <see cref="Events.NpcTraded"/>
    ///     and applies the changes against player state.
    ///
    /// This matches the <c>IEcologySource</c> pattern in the Ecology
    /// module: a minimal interface that lets a sibling provide identity
    /// without coupling.
    /// </summary>
    public interface INpcVisitor
    {
        /// <summary>Stable visitor identifier (e.g., player save id, "player", or a NPC-vs-NPC actor id).</summary>
        string VisitorId { get; }
    }
}
