using ChaosWorld.Data.Runtime.Common;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Pure-function helpers for combat targeting. Faction filtering and
    /// hitbox geometry only — no registry, no state, no physics queries.
    /// </summary>
    public static class Targeting
    {
        /// <summary>
        /// True if <paramref name="attacker"/> and <paramref name="target"/>
        /// belong to different factions, both are non-neutral, and the
        /// target is alive.
        /// </summary>
        public static bool IsValidTarget(IAttacker attacker, IDamageable target)
        {
            if (attacker == null || target == null) return false;
            if (!target.IsAlive)                    return false;
            if (target.Faction   == Faction.Neutral) return false;
            if (attacker.Faction == Faction.Neutral) return false;
            return attacker.Faction != target.Faction;
        }

        /// <summary>
        /// True if <paramref name="target"/>'s position lies inside the
        /// hitbox of <paramref name="def"/> centred on
        /// <paramref name="attacker"/>.
        /// </summary>
        public static bool IsInHitbox(IAttacker attacker, IDamageable target, in AttackDefinition def)
        {
            if (attacker == null || target == null) return false;

            var dx = target.Position.X - attacker.Position.X;
            var dy = target.Position.Y - attacker.Position.Y;

            switch (def.Hitbox)
            {
                case HitboxShape.Radius:
                {
                    var distSq = dx * dx + dy * dy;
                    return distSq <= def.Range * def.Range;
                }
                case HitboxShape.Box:
                {
                    var half = def.Range;
                    return dx >= -half && dx <= half
                        && dy >= -half && dy <= half;
                }
                case HitboxShape.ForwardLine:
                {
                    // Project (dx, dy) onto the attacker's facing vector. The
                    // hitbox is a half-line in [0, Range] with a small lateral
                    // tolerance so the test isn't infinitely thin.
                    var fx = attacker.FacingX;
                    var fy = attacker.FacingY;
                    var fLen2 = fx * fx + fy * fy;
                    if (fLen2 <= 0f) return false;

                    var forward = dx * fx + dy * fy;
                    if (forward < 0f || forward > def.Range * UnitLength(fLen2))
                        return false;

                    // Lateral component (cross-style 2D): perpendicular distance.
                    var lateral = dx * fy - dy * fx;
                    if (lateral < 0f) lateral = -lateral;
                    // Half-cell of slack — keeps the test usable without a separate width field.
                    return lateral <= 0.5f * UnitLength(fLen2);
                }
                default:
                    return false;
            }
        }

        /// <summary>
        /// Hitbox-tagged shorthand for <c>sqrt(facingLengthSquared)</c>,
        /// avoiding the call when the facing vector is already unit length.
        /// </summary>
        private static float UnitLength(float fLen2)
        {
            // Tight on |f|=1; tolerant if the caller didn't pre-normalise.
            return fLen2 > 0.99f && fLen2 < 1.01f ? 1f : (float)System.Math.Sqrt(fLen2);
        }

        public static float DistanceSquared(in Position2D a, in Position2D b)
        {
            var dx = a.X - b.X;
            var dy = a.Y - b.Y;
            return dx * dx + dy * dy;
        }
    }
}
