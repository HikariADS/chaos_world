namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Affiliation tag for combat entities. Used for friendly-fire filtering.
    ///
    /// Stored as <c>byte</c> so an entity can carry one cheaply. Concrete
    /// faction IDs are intentionally project-specific — the values below
    /// are conventions, not hard-coded gameplay (combat treats them as
    /// opaque IDs and only checks equality).
    /// </summary>
    public static class Faction
    {
        public const byte Neutral = 0;
        public const byte Player  = 1;
        public const byte Enemy   = 2;
        public const byte World   = 3; // hazards, traps, environment damage
    }
}
