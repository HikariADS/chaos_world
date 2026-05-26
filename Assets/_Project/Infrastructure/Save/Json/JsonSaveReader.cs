using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ChaosWorld.Core.Save;
using UnityEngine;

namespace ChaosWorld.Infrastructure.Save.Json
{
    /// <summary>
    /// JsonUtility-backed reader. Pairs with <see cref="JsonSaveWriter"/>.
    /// Supports full read, schema-version peek, and metadata-only peek.
    /// </summary>
    public sealed class JsonSaveReader : ISaveReader
    {
        public string FormatId => "json/1";

        private static readonly Regex SchemaVersionRx =
            new Regex("\"schemaVersion\"\\s*:\\s*(-?\\d+)",
                      RegexOptions.Compiled);

        public SaveSnapshot Read(Stream input)
        {
            var text = ReadAllText(input);
            var snap = JsonUtility.FromJson<SaveSnapshot>(text)
                       ?? throw new InvalidDataException("save file is empty or malformed");
            if (snap.schemaVersion <= 0)
                throw new InvalidDataException("save file is missing schemaVersion");
            return snap;
        }

        public int ReadSchemaVersion(Stream input)
        {
            // Cheap targeted parse — does not allocate the full state graph.
            var text  = ReadAllText(input);
            var match = SchemaVersionRx.Match(text);
            if (!match.Success)
                throw new InvalidDataException("save file is missing schemaVersion");
            return int.Parse(match.Groups[1].Value);
        }

        public SaveMetadata ReadMetadata(Stream input)
        {
            // JsonUtility silently ignores fields the target type does not
            // declare, so this materializes only `schemaVersion` + `metadata`.
            var text = ReadAllText(input);
            var peek = JsonUtility.FromJson<MetadataOnly>(text)
                       ?? throw new InvalidDataException("save file is empty or malformed");
            if (peek.metadata == null)
                throw new InvalidDataException("save file is missing metadata");
            if (peek.metadata.schemaVersion <= 0)
                peek.metadata.schemaVersion = peek.schemaVersion;
            return peek.metadata;
        }

        private static string ReadAllText(Stream input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            using var reader = new StreamReader(input, new UTF8Encoding(false), false, 4096, leaveOpen: true);
            return reader.ReadToEnd();
        }

        [Serializable]
        private sealed class MetadataOnly
        {
            public int          schemaVersion;
            public SaveMetadata metadata;
        }
    }
}
