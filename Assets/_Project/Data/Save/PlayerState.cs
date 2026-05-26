using System;
using System.Collections.Generic;

namespace ChaosWorld.Data.Save
{
    /// <summary>
    /// Per-run player state. Pure POCO. No UnityEngine.Object references.
    /// All fields are public to be reachable by JsonUtility from the
    /// Infrastructure.Save module. Declaration order is the on-disk order.
    /// </summary>
    [Serializable]
    public sealed class PlayerState
    {
        public float positionX;
        public float positionY;
        public float health;
        public int   maxHealth;
        public int   currency;
        public List<string> ownedUpgradeIds = new List<string>();
    }
}
