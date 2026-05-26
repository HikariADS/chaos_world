using System;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// A named "form" the weapon may take, selected by
    /// <see cref="WeaponResolver"/> from a <see cref="WeaponTelemetry"/>
    /// snapshot. Carries everything downstream needs to apply the
    /// evolution at attack time:
    ///   - <see cref="Id"/>: stable string identifier (replaces the
    ///     prior <c>WeaponEvolution</c> enum value).
    ///   - <see cref="Modifier"/>: pure stat delta (no mechanic flags;
    ///     <see cref="WeaponModifier"/> is now stats-only).
    ///   - <see cref="Mechanics"/>: bitflag set of behavior toggles.
    ///   - <see cref="Priority"/>: tie-breaker used by the resolver when
    ///     two profiles end up with the same weighted score. Higher
    ///     wins.
    ///
    /// Profiles are configuration values: immutable, identity-by-Id,
    /// owned by the catalogue inside <see cref="WeaponResolver"/>.
    /// </summary>
    public sealed class WeaponEvolutionProfile : IEquatable<WeaponEvolutionProfile>
    {
        public string          Id        { get; }
        public WeaponModifier  Modifier  { get; }
        public WeaponMechanics Mechanics { get; }
        public int             Priority  { get; }

        public WeaponEvolutionProfile(
            string          id,
            WeaponModifier  modifier,
            WeaponMechanics mechanics,
            int             priority)
        {
            if (string.IsNullOrEmpty(id))
                throw new ArgumentException("id must be non-empty", nameof(id));

            Id        = id;
            Modifier  = modifier;
            Mechanics = mechanics;
            Priority  = priority;
        }

        public bool Equals(WeaponEvolutionProfile other)
            => other != null && string.Equals(Id, other.Id, StringComparison.Ordinal);

        public override bool Equals(object obj) => Equals(obj as WeaponEvolutionProfile);

        public override int GetHashCode()
            => Id != null ? StringComparer.Ordinal.GetHashCode(Id) : 0;

        public override string ToString()
            => "Profile(" + Id +
               " prio=" + Priority +
               " mx="   + Mechanics +
               " "      + Modifier + ")";
    }
}
