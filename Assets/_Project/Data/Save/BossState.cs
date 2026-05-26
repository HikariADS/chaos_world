using System;
using System.Collections.Generic;

namespace ChaosWorld.Data.Save
{
    /// <summary>
    /// Per-run boss state. Pure POCO.
    /// </summary>
    [Serializable]
    public sealed class BossState
    {
        public string lastEncounteredBossId;
        public List<string> defeatedBossIds = new List<string>();
    }
}
