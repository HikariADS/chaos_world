using System;

namespace ChaosWorld.Gameplay.Weapon
{
    /// <summary>
    /// Pure stat delta layered on top of a <see cref="WeaponDefinition"/>.
    /// Stats only — mechanic flags live on <see cref="WeaponEvolutionProfile"/>,
    /// not here, so the two concerns can be combined independently.
    ///
    /// Two tables produce modifiers:
    ///   - <see cref="ForTier"/> — keyed by <see cref="WeaponTier"/> (tier
    ///     changes stats but never mechanics).
    ///   - The evolution catalogue inside <see cref="WeaponResolver"/> —
    ///     each <see cref="WeaponEvolutionProfile"/> carries its own
    ///     <see cref="WeaponEvolutionProfile.Modifier"/>.
    ///
    /// <see cref="WeaponRuntime"/> combines tier and profile modifiers with
    /// <see cref="Combine"/> and applies the result to the definition's
    /// base values.
    ///
    /// Math is **strictly integer**:
    ///   - <see cref="DamageFlat"/> adds before percent multipliers.
    ///   - Percent fields are stored as integers where <c>100 = 100%</c>;
    ///     e.g. <c>RangePercent = 130</c> means "+30% range".
    ///   - <see cref="Combine"/> multiplies percents and divides by 100
    ///     (truncating), keeping the result deterministic across platforms.
    /// </summary>
    [Serializable]
    public readonly struct WeaponModifier : IEquatable<WeaponModifier>
    {
        public readonly int DamageFlat;
        public readonly int DamagePercent;
        public readonly int RangePercent;
        public readonly int CooldownPercent;

        public WeaponModifier(
            int damageFlat,
            int damagePercent,
            int rangePercent,
            int cooldownPercent)
        {
            if (damagePercent   < 0) throw new ArgumentOutOfRangeException(nameof(damagePercent),   "must be non-negative");
            if (rangePercent    < 0) throw new ArgumentOutOfRangeException(nameof(rangePercent),    "must be non-negative");
            if (cooldownPercent < 0) throw new ArgumentOutOfRangeException(nameof(cooldownPercent), "must be non-negative");

            DamageFlat      = damageFlat;
            DamagePercent   = damagePercent;
            RangePercent    = rangePercent;
            CooldownPercent = cooldownPercent;
        }

        /// <summary>The neutral modifier — adds nothing, scales nothing.</summary>
        public static readonly WeaponModifier Identity =
            new WeaponModifier(0, 100, 100, 100);

        /// <summary>
        /// Tier table. Tier modifies stats only — mechanics are never
        /// tier-driven (see <see cref="WeaponEvolutionProfile.Mechanics"/>).
        /// </summary>
        public static WeaponModifier ForTier(WeaponTier tier)
        {
            switch (tier)
            {
                case WeaponTier.Mundane:       return new WeaponModifier(0, 100, 100, 100);
                case WeaponTier.Refined:       return new WeaponModifier(0, 115, 105,  95);
                case WeaponTier.Mastercrafted: return new WeaponModifier(0, 130, 110,  90);
                case WeaponTier.Legendary:     return new WeaponModifier(2, 150, 120,  85);
                case WeaponTier.Mythic:        return new WeaponModifier(5, 175, 130,  75);
                default: throw new ArgumentOutOfRangeException(nameof(tier));
            }
        }

        /// <summary>
        /// Layer <paramref name="b"/> on top of <paramref name="a"/>:
        /// flats add, percents multiply (<c>a*b/100</c>, truncating).
        /// </summary>
        public static WeaponModifier Combine(in WeaponModifier a, in WeaponModifier b)
        {
            return new WeaponModifier(
                damageFlat:      a.DamageFlat + b.DamageFlat,
                damagePercent:   (a.DamagePercent   * b.DamagePercent)   / 100,
                rangePercent:    (a.RangePercent    * b.RangePercent)    / 100,
                cooldownPercent: (a.CooldownPercent * b.CooldownPercent) / 100);
        }

        public bool Equals(WeaponModifier other)
            => DamageFlat      == other.DamageFlat      &&
               DamagePercent   == other.DamagePercent   &&
               RangePercent    == other.RangePercent    &&
               CooldownPercent == other.CooldownPercent;

        public override bool Equals(object obj) => obj is WeaponModifier o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = DamageFlat;
                h = (h * 397) ^ DamagePercent;
                h = (h * 397) ^ RangePercent;
                h = (h * 397) ^ CooldownPercent;
                return h;
            }
        }

        public override string ToString()
            => "Mod(dF=" + DamageFlat + ", d%=" + DamagePercent +
               ", r%=" + RangePercent + ", cd%=" + CooldownPercent + ")";
    }
}
