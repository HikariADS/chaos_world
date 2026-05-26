using System;
using System.IO;

namespace ChaosWorld.Infrastructure.Save.Storage
{
    /// <summary>
    /// Atomic file write with backup.
    ///
    /// Algorithm:
    ///   1. Caller writes the new payload to &lt;target&gt;.tmp.
    ///   2. WriteAtomic() promotes the tmp file:
    ///        a. If &lt;target&gt; exists, move it to &lt;target&gt;.bak,
    ///           replacing any older backup.
    ///        b. Move tmp into place as the new &lt;target&gt;.
    ///
    /// File.Replace is preferred where available (atomic on NTFS / APFS);
    /// the fallback path stays correct on platforms that do not implement it.
    /// </summary>
    public sealed class AtomicFileStore
    {
        public bool IsAvailable { get; private set; } = true;

        public Action<Stream> WritePayload { get; set; }

        public void WriteAtomic(string targetPath, string tempPath, string backupPath,
                                Action<Stream> writePayload)
        {
            if (string.IsNullOrEmpty(targetPath)) throw new ArgumentNullException(nameof(targetPath));
            if (string.IsNullOrEmpty(tempPath))   throw new ArgumentNullException(nameof(tempPath));
            if (string.IsNullOrEmpty(backupPath)) throw new ArgumentNullException(nameof(backupPath));
            if (writePayload == null)             throw new ArgumentNullException(nameof(writePayload));

            EnsureDirectory(targetPath);

            // Step 1: write to tmp. fsync via FileStream.Flush(true) where supported.
            using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write,
                                           FileShare.None, 4096, FileOptions.WriteThrough))
            {
                writePayload(fs);
                fs.Flush(true);
            }

            // Step 2: promote tmp into target, preserving backup.
            if (File.Exists(targetPath))
            {
                try
                {
                    File.Replace(tempPath, targetPath, backupPath, ignoreMetadataErrors: true);
                    return;
                }
                catch (PlatformNotSupportedException)
                {
                    // Manual fallback — still safe but not strictly atomic.
                }
            }

            if (File.Exists(backupPath)) File.Delete(backupPath);
            if (File.Exists(targetPath)) File.Move(targetPath, backupPath);
            File.Move(tempPath, targetPath);
        }

        public bool TryRestoreFromBackup(string targetPath, string backupPath)
        {
            if (!File.Exists(backupPath)) return false;
            if (File.Exists(targetPath))  File.Delete(targetPath);
            File.Copy(backupPath, targetPath);
            return true;
        }

        public void DeleteSlotFiles(string targetPath, string tempPath, string backupPath)
        {
            if (File.Exists(tempPath))   File.Delete(tempPath);
            if (File.Exists(targetPath)) File.Delete(targetPath);
            if (File.Exists(backupPath)) File.Delete(backupPath);

            var dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir) && IsDirectoryEmpty(dir))
                Directory.Delete(dir);
        }

        private static bool IsDirectoryEmpty(string path)
        {
            using var e = Directory.EnumerateFileSystemEntries(path).GetEnumerator();
            return !e.MoveNext();
        }

        private static void EnsureDirectory(string filePath)
        {
            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
        }
    }
}
