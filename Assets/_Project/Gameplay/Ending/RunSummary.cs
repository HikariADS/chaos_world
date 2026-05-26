using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Immutable archival record for a single completed run.
    /// Composed of:
    ///
    ///   • <see cref="Reward"/>        — Title / Score / WeaponProfileId / Echo.
    ///   • <see cref="Metrics"/>       — the eleven canonical run metrics.
    ///   • <see cref="WorldSnapshot"/> — seed + ticks + modified chunk count.
    ///   • <see cref="GeneratedAtTicks"/> — the tick the resolver ran at.
    ///
    /// Produced by <see cref="EndingResolver"/>; appended to a
    /// <see cref="RunArchive"/> verbatim — once stored, never mutated,
    /// never overwritten.
    /// </summary>
    [Serializable]
    public readonly struct RunSummary : IEquatable<RunSummary>
    {
        public readonly EndingReward  Reward;
        public readonly RunMetrics    Metrics;
        public readonly WorldSnapshot WorldSnapshot;
        public readonly long          GeneratedAtTicks;

        public RunSummary(EndingReward reward, RunMetrics metrics, WorldSnapshot worldSnapshot, long generatedAtTicks)
        {
            Reward           = reward;
            Metrics          = metrics;
            WorldSnapshot    = worldSnapshot;
            GeneratedAtTicks = generatedAtTicks;
        }

        // Convenience pass-throughs — keep call sites readable without
        // forcing them to walk the nested Reward / WorldSnapshot.
        public string      Title           => Reward.Title;
        public long        Score           => Reward.Score;
        public string      WeaponProfileId => Reward.WeaponProfileId;
        public RunBossEcho Echo            => Reward.Echo;

        public bool Equals(RunSummary other)
            => Reward.Equals(other.Reward) &&
               Metrics.Equals(other.Metrics) &&
               WorldSnapshot.Equals(other.WorldSnapshot) &&
               GeneratedAtTicks == other.GeneratedAtTicks;

        public override bool Equals(object obj) => obj is RunSummary s && Equals(s);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Reward.GetHashCode();
                h = (h * 397) ^ Metrics.GetHashCode();
                h = (h * 397) ^ WorldSnapshot.GetHashCode();
                h = (h * 397) ^ GeneratedAtTicks.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => "Summary[t=" + GeneratedAtTicks + "] " + Reward + " // " + WorldSnapshot;
    }
}
