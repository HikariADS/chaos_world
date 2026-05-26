using System;

namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Per-(visitor, NPC) memory: a single integer in <c>[-100, 100]</c>
    /// that drives price, offer count, and spawn chance.
    ///
    ///   • <see cref="Neutral"/> (= <c>0</c>) is the starting value.
    ///   • <see cref="AddTradeGain"/> applies <c>+1</c> (spec).
    ///   • <see cref="AddAttackPenalty"/> applies <c>−10</c> (spec).
    ///   • <see cref="AddKillPenalty"/> applies <c>−50</c> (spec).
    ///   • All three operations are clamped to <c>[-100, 100]</c>
    ///     internally; the public ctor rejects out-of-range values so
    ///     "constructed = valid" is an invariant.
    ///
    /// Price multiplier (spec): <c>200 − affinity</c>, taken as a
    /// percentage. Examples from the spec:
    ///   • affinity = -100 → ×3.0 (multiplier = 300)
    ///   • affinity =    0 → ×2.0 (multiplier = 200)
    ///   • affinity =  100 → ×1.0 (multiplier = 100)
    /// </summary>
    [Serializable]
    public readonly struct NpcAffinity : IEquatable<NpcAffinity>
    {
        public const int Min = -100;
        public const int Max =  100;

        public readonly int Value;

        public NpcAffinity(int value)
        {
            if (value < Min || value > Max)
                throw new ArgumentOutOfRangeException(nameof(value),
                    "affinity must be in [" + Min + ", " + Max + "]; got " + value);
            Value = value;
        }

        /// <summary>Construct without throwing — out-of-range inputs are clamped to the [-100, 100] range.</summary>
        public static NpcAffinity Clamped(int value)
        {
            int v = value;
            if (v < Min) v = Min;
            if (v > Max) v = Max;
            return new NpcAffinity(v);
        }

        /// <summary>Affinity = 0 — the value an unseen (visitor, NPC) pair reads as.</summary>
        public static readonly NpcAffinity Neutral = default;

        public bool IsNeutral => Value == 0;
        public bool IsFloor   => Value == Min;
        public bool IsCeiling => Value == Max;

        // ----- Spec deltas ------------------------------------------------

        /// <summary>+1, clamped. Applied on every successful trade.</summary>
        public NpcAffinity AddTradeGain()     => Clamped(Value + 1);

        /// <summary>−10, clamped. Applied on each non-fatal attack on the NPC.</summary>
        public NpcAffinity AddAttackPenalty() => Clamped(Value - 10);

        /// <summary>−50, clamped. Applied on the killing blow; replaces (does not stack with) the attack penalty.</summary>
        public NpcAffinity AddKillPenalty()   => Clamped(Value - 50);

        // ----- Spec price formula ----------------------------------------

        /// <summary>
        /// <c>200 − Value</c> as an integer percentage. Multiply the
        /// base price by this and divide by 100 to get the "player
        /// pays NPC" price. Range: <c>100..300</c>.
        /// </summary>
        public int PriceMultiplierPercent => 200 - Value;

        // ----- Equality / formatting -------------------------------------

        public bool Equals(NpcAffinity other) => Value == other.Value;
        public override bool Equals(object obj) => obj is NpcAffinity o && Equals(o);
        public override int  GetHashCode() => Value;
        public override string ToString() => "Affinity(" + Value + ")";
    }
}
