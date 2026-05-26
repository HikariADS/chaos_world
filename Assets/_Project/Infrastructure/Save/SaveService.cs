using System;
using System.Collections.Generic;
using System.IO;
using ChaosWorld.Core.Save;
using ChaosWorld.Data.Save;
using ChaosWorld.Infrastructure.Save.Storage;

namespace ChaosWorld.Infrastructure.Save
{
    /// <summary>
    /// Default ISaveService&lt;SaveState&gt; implementation.
    ///
    /// Responsibilities:
    ///   - own a SaveSerializer (writer + reader + migration pipeline)
    ///   - own an AtomicFileStore (atomic write + backup rotation)
    ///   - manage slot paths
    ///   - stamp metadata (timestamps + trigger) on every save
    ///
    /// No MonoBehaviour, no events, no Unity object references. Triggers
    /// (manual / checkpoint / quit) are part of the API surface; callers
    /// — typically Bootstrap — decide when to invoke each.
    /// </summary>
    public sealed class SaveService : ISaveService<SaveState>
    {
        private readonly SaveSerializer  _serializer;
        private readonly AtomicFileStore _store;
        private readonly SlotPaths       _paths;
        private readonly Func<DateTime>  _utcNow;
        private readonly Func<TimeSpan>  _playTime;

        public SaveService(
            SaveSerializer  serializer,
            AtomicFileStore store,
            SlotPaths       paths,
            Func<DateTime>  utcNow   = null,
            Func<TimeSpan>  playTime = null)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _store      = store      ?? throw new ArgumentNullException(nameof(store));
            _paths      = paths      ?? throw new ArgumentNullException(nameof(paths));
            _utcNow     = utcNow     ?? (() => DateTime.UtcNow);
            _playTime   = playTime   ?? (() => TimeSpan.Zero);
        }

        public bool CanSave => _store.IsAvailable;

        public SaveOutcome Save(int slot, SaveState state, SaveTrigger trigger, string label = null)
        {
            if (slot < 0)
                return SaveOutcome.Fail("slot must be non-negative");
            if (state == null)
                return SaveOutcome.Fail("state must not be null");
            if (!CanSave)
                return SaveOutcome.Fail("storage is unavailable");

            try
            {
                var now      = _utcNow();
                var existing = TryReadMetadata(slot, out var prev) ? prev : null;
                var metadata = new SaveMetadata(
                    slot:           slot,
                    schemaVersion:  SaveVersion.Current,
                    label:          label ?? existing?.label,
                    trigger:        trigger,
                    createdAtUtc:   existing?.CreatedAtUtc ?? now,
                    modifiedAtUtc:  now,
                    playTime:       _playTime());

                _store.WriteAtomic(
                    targetPath: _paths.PrimaryFile(slot),
                    tempPath:   _paths.TempFile(slot),
                    backupPath: _paths.BackupFile(slot),
                    writePayload: stream => _serializer.Serialize(stream, metadata, state));

                return SaveOutcome.Ok(metadata);
            }
            catch (Exception e)
            {
                return SaveOutcome.Fail(e.Message);
            }
        }

        public LoadOutcome<SaveState> Load(int slot)
        {
            var primary = _paths.PrimaryFile(slot);
            if (!File.Exists(primary))
            {
                var backup = _paths.BackupFile(slot);
                if (!File.Exists(backup))
                    return LoadOutcome<SaveState>.Fail($"slot {slot} not found");
                if (!_store.TryRestoreFromBackup(primary, backup))
                    return LoadOutcome<SaveState>.Fail($"slot {slot} backup unreadable");
            }

            try
            {
                using var fs = File.OpenRead(primary);
                var snap = _serializer.Deserialize(fs);
                if (snap?.state == null || snap.metadata == null)
                    return LoadOutcome<SaveState>.Fail($"slot {slot} is corrupt");
                return LoadOutcome<SaveState>.Ok(snap.state, snap.metadata);
            }
            catch (Exception e)
            {
                return LoadOutcome<SaveState>.Fail(e.Message);
            }
        }

        public bool TryReadMetadata(int slot, out SaveMetadata metadata)
        {
            metadata = null;
            var primary = _paths.PrimaryFile(slot);
            if (!File.Exists(primary)) return false;

            try
            {
                using var fs = File.OpenRead(primary);
                metadata = _serializer.DeserializeMetadata(fs);
                return metadata != null;
            }
            catch
            {
                metadata = null;
                return false;
            }
        }

        public bool DeleteSlot(int slot)
        {
            var primary = _paths.PrimaryFile(slot);
            if (!File.Exists(primary) && !File.Exists(_paths.BackupFile(slot)))
                return false;
            _store.DeleteSlotFiles(primary, _paths.TempFile(slot), _paths.BackupFile(slot));
            return true;
        }

        public IReadOnlyList<SaveMetadata> ListSlots()
        {
            var results = new List<SaveMetadata>();
            if (!Directory.Exists(_paths.Root))
                return results;

            var folders = Directory.GetDirectories(_paths.Root);
            Array.Sort(folders, StringComparer.Ordinal);
            foreach (var folder in folders)
            {
                var name = Path.GetFileName(folder);
                if (!SlotPaths.TryParseSlot(name, out var slot)) continue;
                if (TryReadMetadata(slot, out var meta) && meta != null)
                    results.Add(meta);
            }
            return results;
        }
    }
}
