using System;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Output bundle of <see cref="BossResolver.GenerateEchoBoss"/>: the
    /// three peer fields the spec calls for, grouped so the resolver's
    /// signature stays explicit (vs. out-parameters or anonymous tuples).
    ///
    ///   - <see cref="Behavior"/> is a <em>static</em>, pre-baked
    ///     <see cref="BossBehavior"/> picked from the resolver's
    ///     in-process catalogue. Its damage / range / cooldown numbers
    ///     are constants — they are *not* scaled by the player's memory.
    ///     "Echo" only governs *which* behavior in the catalogue is
    ///     selected, never the values inside it.
    ///   - <see cref="Adaptation"/> is the normalized
    ///     <see cref="BossAdaptation"/> the memory implies. Downstream
    ///     (Bootstrap, telemetry) can read it as a "what kind of player
    ///     was this?" snapshot.
    ///   - <see cref="WeaponProfileId"/> is the string Id of the weapon
    ///     evolution profile the player is awarded. The string crosses
    ///     the sibling boundary without dragging a
    ///     <c>WeaponEvolutionProfile</c> type from
    ///     <c>Gameplay.Weapon</c> into the Boss module.
    /// </summary>
    [Serializable]
    public readonly struct BossEcho : IEquatable<BossEcho>
    {
        public readonly BossBehavior   Behavior;
        public readonly BossAdaptation Adaptation;
        public readonly string         WeaponProfileId;

        public BossEcho(
            BossBehavior   behavior,
            BossAdaptation adaptation,
            string         weaponProfileId)
        {
            Behavior        = behavior        ?? throw new ArgumentNullException(nameof(behavior));
            Adaptation      = adaptation;
            WeaponProfileId = weaponProfileId ?? string.Empty;
        }

        public bool Equals(BossEcho other)
            => Equals(Behavior, other.Behavior) &&
               Adaptation.Equals(other.Adaptation) &&
               string.Equals(WeaponProfileId, other.WeaponProfileId, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is BossEcho o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Behavior   != null ? Behavior.GetHashCode() : 0;
                h = (h * 397) ^ Adaptation.GetHashCode();
                h = (h * 397) ^ (WeaponProfileId != null
                                    ? StringComparer.Ordinal.GetHashCode(WeaponProfileId)
                                    : 0);
                return h;
            }
        }

        public override string ToString()
            => "Echo(" + (Behavior != null ? Behavior.Id : "<null>") +
               " " + Adaptation +
               " profile=" + WeaponProfileId + ")";
    }
}
