using System.IO;
using ChaosWorld.Core.Save;

namespace ChaosWorld.Infrastructure.Save
{
    /// <summary>
    /// Format adapter that writes a SaveSnapshot to a byte stream.
    ///
    /// Multiple implementations may coexist (JSON now, binary later); a
    /// SaveService is configured with exactly one writer.
    ///
    /// Implementations MUST produce deterministic byte output for equal
    /// input snapshots, and MUST flush before returning.
    /// </summary>
    public interface ISaveWriter
    {
        /// <summary>Stable identifier (e.g. "json/1").</summary>
        string FormatId { get; }

        /// <summary>Serialize <paramref name="snapshot"/> to <paramref name="output"/>.</summary>
        void Write(Stream output, SaveSnapshot snapshot);
    }
}
