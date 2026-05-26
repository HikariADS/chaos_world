using System;

namespace ChaosWorld.Core.Events
{
    /// <summary>
    /// Opaque handle returned from <see cref="IEventBus.Subscribe{T}(System.Action{T})"/>
    /// and friends. Pass it to <see cref="IEventBus.Unsubscribe"/> to detach.
    ///
    /// Tokens are values (no heap allocation), comparable and equatable.
    /// The default value <see cref="None"/> is never issued by a bus and is
    /// safe to use as a "no subscription" sentinel.
    /// </summary>
    public readonly struct SubscriptionToken : IEquatable<SubscriptionToken>
    {
        public readonly long Id;

        public SubscriptionToken(long id)
        {
            Id = id;
        }

        public static readonly SubscriptionToken None = default;

        public bool IsValid => Id != 0;

        public bool Equals(SubscriptionToken other) => Id == other.Id;
        public override bool Equals(object obj) => obj is SubscriptionToken t && Equals(t);
        public override int GetHashCode() => Id.GetHashCode();

        public static bool operator ==(SubscriptionToken a, SubscriptionToken b) => a.Equals(b);
        public static bool operator !=(SubscriptionToken a, SubscriptionToken b) => !a.Equals(b);

        public override string ToString() => "Token(" + Id + ")";
    }
}
