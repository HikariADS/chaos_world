using System;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// Derived combat stats (capabilities), not counters. Counters live in
    /// <see cref="TelemetryState"/>. Schema versioning lives in the Save module.
    /// </summary>
    [Serializable]
    public sealed class StatsState
    {
        public int   MaxHealth       { get; }
        public int   AttackPower     { get; }
        public int   Defense         { get; }
        public float MoveSpeed       { get; }
        public float CriticalChance  { get; }
        public int   MagicPower      { get; }

        public StatsState(
            int   maxHealth      = 0,
            int   attackPower    = 0,
            int   defense        = 0,
            float moveSpeed      = 0f,
            float criticalChance = 0f,
            int   magicPower     = 0)
        {
            MaxHealth      = maxHealth;
            AttackPower    = attackPower;
            Defense        = defense;
            MoveSpeed      = moveSpeed;
            CriticalChance = criticalChance;
            MagicPower     = magicPower;
        }

        public static readonly StatsState Empty = new StatsState();

        public StatsState With(
            int?   maxHealth      = null,
            int?   attackPower    = null,
            int?   defense        = null,
            float? moveSpeed      = null,
            float? criticalChance = null,
            int?   magicPower     = null)
            => new StatsState(
                maxHealth      ?? MaxHealth,
                attackPower    ?? AttackPower,
                defense        ?? Defense,
                moveSpeed      ?? MoveSpeed,
                criticalChance ?? CriticalChance,
                magicPower     ?? MagicPower);

        public override string ToString()
            => "Stats(hp=" + MaxHealth + ", atk=" + AttackPower + ", def=" + Defense +
               ", spd=" + MoveSpeed + ", crit=" + CriticalChance + ", mag=" + MagicPower + ")";
    }
}
