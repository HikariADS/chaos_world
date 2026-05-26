namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Phase of an in-flight <see cref="AttackRuntime"/>.
    ///
    /// Lifecycle:
    ///   Windup → Active → Recovery → Done
    ///
    /// Hits resolve exactly once on the Windup→Active transition. The
    /// attacker is locked (can't begin another attack) until <c>Done</c>.
    /// </summary>
    public enum AttackPhase : byte
    {
        Windup   = 0,
        Active   = 1,
        Recovery = 2,
        Done     = 3,
    }
}
