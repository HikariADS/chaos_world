using System.IO;
using ChaosWorld.Core.Save;

namespace ChaosWorld.Infrastructure.Save
{
    /// <summary>
    /// Format adapter that reads a SaveSnapshot (or just its metadata /
    /// schema version) from a byte stream. Pairs with ISaveWriter.
    /// </summary>
    public interface ISaveReader
    {
        /// <summary>Stable identifier matching the writer that produced the file.</summary>
        string FormatId { get; }

        /// <summary>Deserialize the full snapshot.</summary>
        SaveSnapshot Read(Stream input);

        /// <summary>
        /// Partial load: returns just the schema version from the file
        /// without materializing the full state graph.
        /// </summary>
        int ReadSchemaVersion(Stream input);

        /// <summary>
        /// Partial load: returns just the metadata (used by slot listing
        /// and the Save debug window).
        /// </summary>
        SaveMetadata ReadMetadata(Stream input);
    }
}
