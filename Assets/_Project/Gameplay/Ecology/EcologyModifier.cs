using System;

namespace ChaosWorld.Gameplay.Ecology
{
    /// <summary>
    /// The full ecology effect surface, expressed as five integer
    /// percentages. The same struct is used two ways:
    ///
    ///   • As a <strong>baseline</strong> — <see cref="Neutral"/> is the
    ///     all-100% "world unchanged" reading.
    ///   • As a <strong>delta</strong> — a single <see cref="EcologyRule"/>
    ///     stores an <c>Effect</c> whose fields are signed deltas added to
    ///     the running modifier when the rule fires. <see cref="Identity"/>
    ///     is the additive zero (no effect).
    ///
    /// Field semantics (matched to the four spec effects):
    ///
    ///   • <see cref="SpawnRatePercent"/>       — applies to monster spawns
    ///     (Effect: "kill many same monster → fewer spawns").
    ///   • <see cref="StrengthPercent"/>        — applies to monster stat
    ///     scaling (Effect: "kill many same monster → stronger").
    ///   • <see cref="DensityPercent"/>         — applies to ore / resource
    ///     density (Effect: "mine many same ore → lower density").
    ///   • <see cref="NpcAppearancePercent"/>   — applies to NPC appearance
    ///     rate (Effect: "kill many npc → lower npc appearance").
    ///   • <see cref="StructureChancePercent"/> — applies to structure
    ///     placement (Effect: "place many blocks → more structures").
    ///
    /// Combine is field-wise integer addition (no overflow guard — both
    /// operands are int and bounded by rule authoring). Final modifiers
    /// should be passed through <see cref="ClampedToDefaultBounds"/>
    /// before being read by external systems, to keep magnitudes sane.
    /// </summary>
    [Serializable]
    public readonly struct EcologyModifier : IEquatable<EcologyModifier>
    {
        public readonly int SpawnRatePercent;
        public readonly int StrengthPercent;
        public readonly int DensityPercent;
        public readonly int NpcAppearancePercent;
        public readonly int StructureChancePercent;

        public EcologyModifier(
            int spawnRatePercent,
            int strengthPercent,
            int densityPercent,
            int npcAppearancePercent,
            int structureChancePercent)
        {
            SpawnRatePercent       = spawnRatePercent;
            StrengthPercent        = strengthPercent;
            DensityPercent         = densityPercent;
            NpcAppearancePercent   = npcAppearancePercent;
            StructureChancePercent = structureChancePercent;
        }

        /// <summary>All-100 (no modulation). Use as the resolver's starting baseline.</summary>
        public static readonly EcologyModifier Neutral =
            new EcologyModifier(100, 100, 100, 100, 100);

        /// <summary>All-zero. Additive identity for combining deltas.</summary>
        public static readonly EcologyModifier Identity = default;

        /// <summary>
        /// Field-wise integer addition. Used to fold a rule's effect
        /// into the running modifier:
        ///   <c>running = running.Combine(rule.Effect)</c>.
        /// </summary>
        public EcologyModifier Combine(in EcologyModifier delta)
            => new EcologyModifier(
                SpawnRatePercent       + delta.SpawnRatePercent,
                StrengthPercent        + delta.StrengthPercent,
                DensityPercent         + delta.DensityPercent,
                NpcAppearancePercent   + delta.NpcAppearancePercent,
                StructureChancePercent + delta.StructureChancePercent);

        /// <summary>
        /// Default sane clamp for a resolved modifier:
        ///
        ///   • SpawnRate     ∈ [10, 200]   (never zero out, never 2× max)
        ///   • Strength      ∈ [50, 300]
        ///   • Density       ∈ [10, 200]
        ///   • NpcAppearance ∈ [ 0, 200]   (can fully suppress NPCs)
        ///   • Structure     ∈ [ 0, 300]
        ///
        /// These bounds are intentionally fixed in the type, not authored —
        /// they exist to prevent rule misauthoring from producing nonsense
        /// values (negative spawn rate, 1000% strength). If a future ruleset
        /// needs different limits, expose a per-field overload on
        /// <see cref="EcologyResolver"/>; do not raise these.
        /// </summary>
        public EcologyModifier ClampedToDefaultBounds()
            => new EcologyModifier(
                Clamp(SpawnRatePercent,       10, 200),
                Clamp(StrengthPercent,        50, 300),
                Clamp(DensityPercent,         10, 200),
                Clamp(NpcAppearancePercent,    0, 200),
                Clamp(StructureChancePercent,  0, 300));

        private static int Clamp(int v, int lo, int hi)
            => v < lo ? lo : (v > hi ? hi : v);

        public bool Equals(EcologyModifier other)
            => SpawnRatePercent       == other.SpawnRatePercent &&
               StrengthPercent        == other.StrengthPercent  &&
               DensityPercent         == other.DensityPercent   &&
               NpcAppearancePercent   == other.NpcAppearancePercent &&
               StructureChancePercent == other.StructureChancePercent;

        public override bool Equals(object obj) => obj is EcologyModifier o && Equals(o);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = SpawnRatePercent;
                h = (h * 397) ^ StrengthPercent;
                h = (h * 397) ^ DensityPercent;
                h = (h * 397) ^ NpcAppearancePercent;
                h = (h * 397) ^ StructureChancePercent;
                return h;
            }
        }

        public override string ToString()
            => "Mod(spawn=" + SpawnRatePercent +
               "%, str=" + StrengthPercent +
               "%, dens=" + DensityPercent +
               "%, npc=" + NpcAppearancePercent +
               "%, struct=" + StructureChancePercent + "%)";
    }
}
