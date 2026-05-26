namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Anything <see cref="BossRuntime"/> treats as "a boss". Exposes only
    /// the static <see cref="BossDefinition"/> (id + phase / behavior
    /// catalogue). Any per-instance dynamic state (position, current HP,
    /// animation) is the concern of whatever Bootstrap composes around the
    /// boss — it never reaches this module.
    /// </summary>
    public interface IBoss
    {
        BossDefinition Definition { get; }
    }
}
