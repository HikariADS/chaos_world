using System;
using ChaosWorld.Core.Events;

namespace ChaosWorld.Gameplay.Weapon.Events
{
    /// <summary>
    /// Published when <see cref="WeaponRuntime.EvaluateEvolution"/>
    /// changes the loadout's current
    /// <see cref="WeaponEvolutionProfile"/>. Fires **only** on a
    /// transition (<c>previousProfileId != currentProfileId</c>); a
    /// re-evaluation that resolves to the same profile is silent.
    /// </summary>
    [Serializable]
    public readonly struct WeaponEvolved : IEvent
    {
        public readonly string UserId;
        public readonly string WeaponId;
        public readonly string PreviousProfileId;
        public readonly string CurrentProfileId;
        public readonly long   TimestampTicks;

        public WeaponEvolved(
            string userId,
            string weaponId,
            string previousProfileId,
            string currentProfileId,
            long   timestampTicks)
        {
            UserId            = userId            ?? string.Empty;
            WeaponId          = weaponId          ?? string.Empty;
            PreviousProfileId = previousProfileId ?? string.Empty;
            CurrentProfileId  = currentProfileId  ?? string.Empty;
            TimestampTicks    = timestampTicks;
        }

        public override string ToString()
            => "WeaponEvolved(" + UserId + "/" + WeaponId +
               " " + PreviousProfileId + "→" + CurrentProfileId +
               " @" + TimestampTicks + ")";
    }
}
