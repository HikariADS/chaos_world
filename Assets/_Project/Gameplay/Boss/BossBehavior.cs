using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Authored "what the boss does" data: a deterministic, ordered list
    /// of pattern Ids plus the base stats those patterns reference. The
    /// rotation order is fixed at construction — no randomness, no AI
    /// learning, no ML. A <see cref="BossPhase"/> picks which behavior is
    /// active and scales its <see cref="BaseDamage"/> / <see cref="BaseCooldownTicks"/>
    /// at attack-resolution time.
    ///
    /// The pattern Ids are opaque strings — Boss does not interpret them;
    /// Bootstrap (or a future Combat bridge) translates each Id into a
    /// Combat attack request. This keeps Boss strictly upstream of
    /// Combat.
    /// </summary>
    public sealed class BossBehavior : IEquatable<BossBehavior>
    {
        public string                  Id                { get; }
        public IReadOnlyList<string>   Patterns          { get; }
        public int                     BaseDamage        { get; }
        public int                     BaseRange         { get; }
        public long                    BaseCooldownTicks { get; }

        public BossBehavior(
            string         id,
            IList<string>  patterns,
            int            baseDamage,
            int            baseRange,
            long           baseCooldownTicks)
        {
            if (string.IsNullOrEmpty(id))      throw new ArgumentException("id required",       nameof(id));
            if (patterns == null)              throw new ArgumentNullException(nameof(patterns));
            if (patterns.Count == 0)           throw new ArgumentException("at least one pattern required", nameof(patterns));
            if (baseDamage        < 0) throw new ArgumentOutOfRangeException(nameof(baseDamage));
            if (baseRange         < 0) throw new ArgumentOutOfRangeException(nameof(baseRange));
            if (baseCooldownTicks < 0L) throw new ArgumentOutOfRangeException(nameof(baseCooldownTicks));

            var snapshot = new string[patterns.Count];
            for (int i = 0; i < patterns.Count; i++)
            {
                var p = patterns[i];
                if (string.IsNullOrEmpty(p))
                    throw new ArgumentException("pattern id must be non-empty", nameof(patterns));
                snapshot[i] = p;
            }

            Id                = id;
            Patterns          = snapshot;
            BaseDamage        = baseDamage;
            BaseRange         = baseRange;
            BaseCooldownTicks = baseCooldownTicks;
        }

        public bool Equals(BossBehavior other)
            => other != null && string.Equals(Id, other.Id, StringComparison.Ordinal);

        public override bool Equals(object obj) => Equals(obj as BossBehavior);

        public override int GetHashCode()
            => Id != null ? StringComparer.Ordinal.GetHashCode(Id) : 0;

        public override string ToString()
            => "Behavior(" + Id +
               " patterns=" + Patterns.Count +
               " dmg=" + BaseDamage +
               " rng=" + BaseRange +
               " cd="  + BaseCooldownTicks + ")";
    }
}
