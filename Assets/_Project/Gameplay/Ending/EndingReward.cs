using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// The "outcome card" the player sees / the archive remembers — the
    /// resolver's primary product. <see cref="RunSummary"/> wraps this
    /// together with the full <see cref="RunMetrics"/> and a
    /// <see cref="WorldSnapshot"/>.
    ///
    /// Carries exactly the four output fields the spec lists for the
    /// summary: <see cref="Title"/>, <see cref="Score"/>,
    /// <see cref="WeaponProfileId"/>, <see cref="Echo"/> — all
    /// immutable, all deterministically derived from the run source.
    /// </summary>
    [Serializable]
    public readonly struct EndingReward : IEquatable<EndingReward>
    {
        public readonly string      Title;
        public readonly long        Score;
        public readonly string      WeaponProfileId;
        public readonly RunBossEcho Echo;

        public EndingReward(string title, long score, string weaponProfileId, RunBossEcho echo)
        {
            if (string.IsNullOrEmpty(title)) throw new ArgumentException("title required", nameof(title));
            if (score < 0L) throw new ArgumentOutOfRangeException(nameof(score), "score must be non-negative");

            Title           = title;
            Score           = score;
            WeaponProfileId = weaponProfileId ?? string.Empty;
            Echo            = echo;
        }

        public bool Equals(EndingReward other)
            => string.Equals(Title,           other.Title,           StringComparison.Ordinal) &&
               Score == other.Score &&
               string.Equals(WeaponProfileId, other.WeaponProfileId, StringComparison.Ordinal) &&
               Echo.Equals(other.Echo);

        public override bool Equals(object obj) => obj is EndingReward r && Equals(r);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Title != null ? StringComparer.Ordinal.GetHashCode(Title) : 0;
                h = (h * 397) ^ Score.GetHashCode();
                h = (h * 397) ^ (WeaponProfileId != null ? StringComparer.Ordinal.GetHashCode(WeaponProfileId) : 0);
                h = (h * 397) ^ Echo.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "Reward(" + Title + " / " + Score + " / weapon=" + WeaponProfileId + " / " + Echo + ")";
    }
}
