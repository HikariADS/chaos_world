namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Optional behavioural extension of <see cref="IDamageable"/>. An
    /// entity that wants to react to combat events (e.g. trigger a future
    /// reaction state, mark a hit-confirm flag, log a custom telemetry
    /// trace) implements this in addition to <see cref="IDamageable"/>.
    ///
    /// Combat never requires this interface to be present — it is purely a
    /// hook for richer implementers. Plain <see cref="IDamageable"/>s are
    /// fully damageable without it.
    /// </summary>
    public interface IHitReceiver
    {
        /// <summary>
        /// Inspect the incoming damage. Return <c>true</c> to short-circuit
        /// the hit (treated as a parry: no damage, no iframes, no
        /// <see cref="DamageSystem"/> mutation; combat publishes
        /// <c>ParrySucceeded</c>). Return <c>false</c> to let normal damage
        /// flow.
        /// </summary>
        bool TryParry(in DamageContext context);

        /// <summary>Called after a non-parried hit resolves. Pure reaction hook, no return.</summary>
        void OnHit(in DamageResult result);
    }
}
