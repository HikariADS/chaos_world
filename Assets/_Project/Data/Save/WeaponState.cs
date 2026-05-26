using System;
using System.Collections.Generic;

namespace ChaosWorld.Data.Save
{
    /// <summary>
    /// Per-run weapon state. Pure POCO.
    /// </summary>
    [Serializable]
    public sealed class WeaponState
    {
        public string equippedWeaponId;
        public int    equippedWeaponLevel;
        public List<string> ownedWeaponIds = new List<string>();
    }
}
