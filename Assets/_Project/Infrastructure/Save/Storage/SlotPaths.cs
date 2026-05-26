using System;
using System.IO;

namespace ChaosWorld.Infrastructure.Save.Storage
{
    /// <summary>
    /// Per-slot path conventions.
    ///
    /// Layout (one folder per slot keeps the primary file, its tmp, and
    /// its backup co-located):
    ///
    ///   &lt;root&gt;/slot00/save.json
    ///   &lt;root&gt;/slot00/save.json.tmp   (transient during write)
    ///   &lt;root&gt;/slot00/save.json.bak   (previous version)
    ///
    /// File extension is part of the writer's format (json/1 → ".json").
    /// A future binary adapter swaps the extension.
    /// </summary>
    public sealed class SlotPaths
    {
        public string Root      { get; }
        public string Extension { get; }

        public SlotPaths(string root, string extension = ".json")
        {
            if (string.IsNullOrEmpty(root))
                throw new ArgumentException("root must be non-empty", nameof(root));
            if (string.IsNullOrEmpty(extension) || !extension.StartsWith("."))
                throw new ArgumentException("extension must start with '.'", nameof(extension));
            Root      = root;
            Extension = extension;
        }

        public string SlotFolder(int slot) =>
            Path.Combine(Root, "slot" + slot.ToString("D2"));

        public string PrimaryFile(int slot) =>
            Path.Combine(SlotFolder(slot), "save" + Extension);

        public string BackupFile(int slot)  => PrimaryFile(slot) + ".bak";
        public string TempFile(int slot)    => PrimaryFile(slot) + ".tmp";

        public static bool TryParseSlot(string folderName, out int slot)
        {
            slot = -1;
            if (folderName == null) return false;
            if (!folderName.StartsWith("slot", StringComparison.Ordinal)) return false;
            return int.TryParse(folderName.Substring(4), out slot);
        }
    }
}
