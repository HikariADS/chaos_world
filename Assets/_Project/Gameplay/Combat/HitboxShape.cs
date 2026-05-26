namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>Shape of an attack's hit volume in 2D world space.</summary>
    public enum HitboxShape : byte
    {
        /// <summary>Forward line from attacker → direction, of length <c>Range</c>.</summary>
        ForwardLine = 0,

        /// <summary>Circle centred on attacker, of <c>Range</c> radius.</summary>
        Radius      = 1,

        /// <summary>Axis-aligned box of width <c>Range</c> × <c>Range</c> centred on attacker.</summary>
        Box         = 2,
    }
}
