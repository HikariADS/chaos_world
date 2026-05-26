using System;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Immutable view of the ending portal at a point in time. The
    /// <see cref="EndingRuntime"/> owns the live mutable state; this
    /// struct is what callers see (via <c>SpawnPortal</c>'s return
    /// value and via <see cref="RunSnapshot.Portal"/>).
    ///
    /// Portal rules:
    ///   • Exactly one portal can exist per <see cref="EndingRuntime"/>.
    ///   • Once spawned, it persists until interacted with.
    ///   • Repeated interactions are ignored — the portal records only
    ///     the first <see cref="EnteredAtTicks"/>.
    /// </summary>
    [Serializable]
    public readonly struct EndingPortal : IEquatable<EndingPortal>
    {
        public readonly string          PortalId;
        public readonly EndingCondition Condition;
        public readonly long            SpawnedAtTicks;
        public readonly bool            Entered;
        public readonly string          EnteredByTargetId;
        public readonly long            EnteredAtTicks;

        public EndingPortal(
            string          portalId,
            EndingCondition condition,
            long            spawnedAtTicks,
            bool            entered,
            string          enteredByTargetId,
            long            enteredAtTicks)
        {
            PortalId          = portalId          ?? string.Empty;
            Condition         = condition;
            SpawnedAtTicks    = spawnedAtTicks;
            Entered           = entered;
            EnteredByTargetId = enteredByTargetId ?? string.Empty;
            EnteredAtTicks    = enteredAtTicks;
        }

        public static readonly EndingPortal None = default;

        public bool IsSpawned => !string.IsNullOrEmpty(PortalId);

        public bool Equals(EndingPortal other)
            => string.Equals(PortalId, other.PortalId, StringComparison.Ordinal) &&
               Condition.Equals(other.Condition) &&
               SpawnedAtTicks == other.SpawnedAtTicks &&
               Entered        == other.Entered &&
               string.Equals(EnteredByTargetId, other.EnteredByTargetId, StringComparison.Ordinal) &&
               EnteredAtTicks == other.EnteredAtTicks;

        public override bool Equals(object obj) => obj is EndingPortal p && Equals(p);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = PortalId != null ? StringComparer.Ordinal.GetHashCode(PortalId) : 0;
                h = (h * 397) ^ Condition.GetHashCode();
                h = (h * 397) ^ SpawnedAtTicks.GetHashCode();
                h = (h * 397) ^ (Entered ? 1 : 0);
                h = (h * 397) ^ (EnteredByTargetId != null ? StringComparer.Ordinal.GetHashCode(EnteredByTargetId) : 0);
                h = (h * 397) ^ EnteredAtTicks.GetHashCode();
                return h;
            }
        }

        public override string ToString()
            => IsSpawned
                ? "Portal(" + PortalId + (Entered ? " entered@" + EnteredAtTicks + " by " + EnteredByTargetId : " awaiting") + ")"
                : "Portal(none)";
    }
}
