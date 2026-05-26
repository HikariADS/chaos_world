using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Local shadow of <c>Boss.BossEcho</c>: the static behaviour
    /// identifier + the normalized adaptation + the weapon profile the
    /// final-boss generator settled on. Bootstrap pre-computes this via
    /// <c>Boss.BossResolver.GenerateEchoBoss(memory)</c> and projects
    /// to <see cref="RunBossEcho"/> at the sibling boundary.
    ///
    /// The Ending module treats this as an opaque passthrough — the
    /// resolver does not derive an echo from anything; it only copies
    /// the value from the run source into <see cref="EndingReward"/>.
    /// </summary>
    [Serializable]
    public readonly struct RunBossEcho : IEquatable<RunBossEcho>
    {
        public readonly string            BehaviorId;
        public readonly RunBossAdaptation Adaptation;
        public readonly string            WeaponProfileId;

        public RunBossEcho(string behaviorId, RunBossAdaptation adaptation, string weaponProfileId)
        {
            BehaviorId      = behaviorId      ?? string.Empty;
            Adaptation      = adaptation;
            WeaponProfileId = weaponProfileId ?? string.Empty;
        }

        public static readonly RunBossEcho Empty = default;

        public bool IsEmpty
            => string.IsNullOrEmpty(BehaviorId)
            && string.IsNullOrEmpty(WeaponProfileId)
            && Adaptation.IsNeutral;

        public bool Equals(RunBossEcho other)
            => string.Equals(BehaviorId,      other.BehaviorId,      StringComparison.Ordinal) &&
               Adaptation.Equals(other.Adaptation) &&
               string.Equals(WeaponProfileId, other.WeaponProfileId, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is RunBossEcho e && Equals(e);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = BehaviorId != null ? StringComparer.Ordinal.GetHashCode(BehaviorId) : 0;
                h = (h * 397) ^ Adaptation.GetHashCode();
                h = (h * 397) ^ (WeaponProfileId != null ? StringComparer.Ordinal.GetHashCode(WeaponProfileId) : 0);
                return h;
            }
        }

        public override string ToString()
            => "Echo(" + BehaviorId + " / " + WeaponProfileId + " / " + Adaptation + ")";
    }
}
