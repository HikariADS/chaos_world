namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>Origin tag for a <see cref="DamageContext"/>. Used by telemetry / events.</summary>
    public enum DamageSource : byte
    {
        Melee       = 0,
        Projectile  = 1,
        Environment = 2, // world hazards (traps, lava, falling, etc.)
        Reflected   = 3, // counter-damage from a parry / thorns
    }
}
