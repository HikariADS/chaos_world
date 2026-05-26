using System;
using ChaosWorld.Core.Save;
using ChaosWorld.Data.Save;

namespace ChaosWorld.Infrastructure.Save
{
    /// <summary>
    /// In-memory bundle of everything that ends up on disk for one save:
    ///   schemaVersion + SaveMetadata + SaveState
    ///
    /// Field declaration order = on-disk order. Do not reorder.
    /// </summary>
    [Serializable]
    public sealed class SaveSnapshot
    {
        public int          schemaVersion;
        public SaveMetadata metadata;
        public SaveState    state;

        public SaveSnapshot() { }

        public SaveSnapshot(int schemaVersion, SaveMetadata metadata, SaveState state)
        {
            this.schemaVersion = schemaVersion;
            this.metadata      = metadata;
            this.state         = state;
        }
    }
}
