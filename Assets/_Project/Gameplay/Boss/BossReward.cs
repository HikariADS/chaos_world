using System;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// What the player receives when <see cref="BossRuntime.Complete"/>
    /// closes out a successful encounter. Three concerns are exposed as
    /// peer fields:
    ///
    ///   - <see cref="WeaponProfileId"/>: a *string* hint that Bootstrap
    ///     can map onto a <c>WeaponEvolutionProfile</c> in
    ///     <c>Gameplay.Weapon</c>. We cannot import the
    ///     <c>WeaponEvolutionProfile</c> type here — Boss and Weapon are
    ///     siblings — so the contract crosses the boundary as an Id.
    ///   - <see cref="Score"/>: integer "how well did the player do",
    ///     derived deterministically from the memory + the boss's tuning.
    ///   - <see cref="BossId"/> and <see cref="TimestampTicks"/>: metadata.
    ///
    /// Immutable. Boss never owns persistence — Bootstrap stores or
    /// publishes the reward however it wants downstream of Save.
    /// </summary>
    [Serializable]
    public readonly struct BossReward : IEquatable<BossReward>
    {
        public readonly string BossId;
        public readonly string WeaponProfileId;
        public readonly int    Score;
        public readonly long   TimestampTicks;

        public BossReward(string bossId, string weaponProfileId, int score, long timestampTicks)
        {
            BossId          = bossId          ?? string.Empty;
            WeaponProfileId = weaponProfileId ?? string.Empty;
            Score           = score;
            TimestampTicks  = timestampTicks;
        }

        public bool Equals(BossReward other)
            => string.Equals(BossId,          other.BossId,          StringComparison.Ordinal) &&
               string.Equals(WeaponProfileId, other.WeaponProfileId, StringComparison.Ordinal) &&
               Score          == other.Score &&
               TimestampTicks == other.TimestampTicks;

        public override bool Equals(object obj) => obj is BossReward o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = BossId          != null ? StringComparer.Ordinal.GetHashCode(BossId)          : 0;
                h = (h * 397) ^ (WeaponProfileId != null ? StringComparer.Ordinal.GetHashCode(WeaponProfileId) : 0);
                h = (h * 397) ^ Score;
                h = (h * 397) ^ TimestampTicks.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "BossReward(boss=" + BossId +
               ", profile=" + WeaponProfileId +
               ", score=" + Score +
               ", @" + TimestampTicks + ")";
    }
}
