using System.IO;
using System.Text;
using ChaosWorld.Core.Save;
using UnityEngine;

namespace ChaosWorld.Infrastructure.Save.Json
{
    /// <summary>
    /// JsonUtility-backed writer. Produces pretty-printed UTF-8 JSON with
    /// no BOM. Output is deterministic for equal input snapshots because
    /// JsonUtility serializes fields in source-declaration order.
    /// </summary>
    public sealed class JsonSaveWriter : ISaveWriter
    {
        public string FormatId => "json/1";

        private readonly bool _prettyPrint;

        public JsonSaveWriter(bool prettyPrint = true)
        {
            _prettyPrint = prettyPrint;
        }

        public void Write(Stream output, SaveSnapshot snapshot)
        {
            if (output   == null) throw new System.ArgumentNullException(nameof(output));
            if (snapshot == null) throw new System.ArgumentNullException(nameof(snapshot));

            // Force schemaVersion on the wire to match the snapshot's metadata
            // so a single source of truth lives next to the data.
            if (snapshot.metadata != null)
                snapshot.schemaVersion = snapshot.metadata.schemaVersion;

            var json  = JsonUtility.ToJson(snapshot, _prettyPrint);
            var bytes = new UTF8Encoding(false).GetBytes(json);

            output.Write(bytes, 0, bytes.Length);
            output.Flush();
        }
    }
}
