namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// The three kinds of interaction the NPC module tracks. Each one
    /// carries a fixed integer delta to <see cref="NpcAffinity"/> per
    /// the spec:
    ///
    ///   <see cref="Trade"/>   → <c>+1</c>
    ///   <see cref="Attack"/>  → <c>−10</c>
    ///   <see cref="Kill"/>    → <c>−50</c>
    ///
    /// The asymmetry (trade gain ≪ attack/kill penalty) is intentional —
    /// the spec explicitly calls out "Affinity increase &lt; Affinity
    /// decrease".
    ///
    /// <see cref="Kill"/> is special: <see cref="NpcRuntime.RecordInteraction"/>
    /// treats it as the atomic "this NPC just died" path — it applies
    /// the penalty, publishes <c>NpcAffinityChanged</c>, publishes
    /// <c>NpcKilled</c>, despawns the instance, and publishes
    /// <c>NpcDespawned</c> in that order.
    /// </summary>
    public enum InteractionKind
    {
        Trade  = 0,
        Attack = 1,
        Kill   = 2,
    }
}
