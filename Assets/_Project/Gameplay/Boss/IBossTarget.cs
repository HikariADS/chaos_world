namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// The entity an encounter is *against* (typically the player). Used
    /// purely as an opaque key by <see cref="BossRuntime"/> — the runtime
    /// looks up the active encounter for a target by
    /// <see cref="TargetId"/>. It deliberately does *not* expose health,
    /// position, or any combat surface: that's <c>Gameplay.Combat</c>'s
    /// concern, and Boss is a sibling of Combat (no reference).
    /// </summary>
    public interface IBossTarget
    {
        string TargetId { get; }
    }
}
