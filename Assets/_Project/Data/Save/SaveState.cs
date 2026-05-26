using System;

namespace ChaosWorld.Data.Save
{
    /// <summary>
    /// Aggregate root for an entire saved run.
    ///
    /// The order of fields is the on-disk order. Adding a field is
    /// non-breaking (JsonUtility ignores unknown fields on load, defaults
    /// missing fields). Removing or renaming a field is breaking and MUST
    /// be performed via a SaveMigration step (Infrastructure.Save).
    /// </summary>
    [Serializable]
    public sealed class SaveState
    {
        public PlayerState player = new PlayerState();
        public WorldState  world  = new WorldState();
        public WeaponState weapon = new WeaponState();
        public BossState   boss   = new BossState();
    }
}
