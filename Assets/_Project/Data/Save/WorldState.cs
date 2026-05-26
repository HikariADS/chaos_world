using System;
using System.Collections.Generic;

namespace ChaosWorld.Data.Save
{
    /// <summary>
    /// Per-run world state. Pure POCO.
    /// </summary>
    [Serializable]
    public sealed class WorldState
    {
        public string currentZone;
        public int    seed;
        public List<string> visitedZoneIds  = new List<string>();
        public List<string> unlockedFlagIds = new List<string>();
    }
}
