using System;
using System.IO;
using ChaosWorld.Core.Save;
using ChaosWorld.Data.Save;

namespace ChaosWorld.Infrastructure.Save
{
    /// <summary>
    /// Glue between the format adapter (ISaveWriter / ISaveReader) and the
    /// version migration pipeline. No I/O of its own — works on streams.
    /// </summary>
    public sealed class SaveSerializer
    {
        private readonly ISaveWriter   _writer;
        private readonly ISaveReader   _reader;
        private readonly SaveMigration _migration;

        public SaveSerializer(
            ISaveWriter   writer,
            ISaveReader   reader,
            SaveMigration migration)
        {
            _writer    = writer    ?? throw new ArgumentNullException(nameof(writer));
            _reader    = reader    ?? throw new ArgumentNullException(nameof(reader));
            _migration = migration ?? throw new ArgumentNullException(nameof(migration));
        }

        public string FormatId => _writer.FormatId;

        public void Serialize(Stream output, SaveMetadata metadata, SaveState state)
        {
            if (metadata == null) throw new ArgumentNullException(nameof(metadata));
            if (state    == null) throw new ArgumentNullException(nameof(state));

            metadata.schemaVersion = SaveVersion.Current.Value;
            var snapshot = new SaveSnapshot(SaveVersion.Current.Value, metadata, state);
            _writer.Write(output, snapshot);
        }

        public SaveSnapshot Deserialize(Stream input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            var snapshot = _reader.Read(input);
            _migration.Migrate(snapshot);
            return snapshot;
        }

        public SaveMetadata DeserializeMetadata(Stream input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return _reader.ReadMetadata(input);
        }

        public int DeserializeSchemaVersion(Stream input)
        {
            if (input == null) throw new ArgumentNullException(nameof(input));
            return _reader.ReadSchemaVersion(input);
        }
    }
}
