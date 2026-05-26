using System;

namespace ChaosWorld.Core.Save
{
    /// <summary>
    /// Plain metadata for a single save slot. Pure POCO — no UnityEngine
    /// references — so it can live in Core and be embedded inside save files
    /// or read in isolation for partial loads (slot list).
    ///
    /// Fields are deliberately public for JsonUtility compatibility. They
    /// MUST be kept in declaration order between versions; migrations rename
    /// or add fields, never reorder.
    /// </summary>
    [Serializable]
    public sealed class SaveMetadata
    {
        public int    slot;
        public int    schemaVersion;
        public string label;
        public string trigger;
        public long   createdAtUtcTicks;
        public long   modifiedAtUtcTicks;
        public long   playTimeTicks;

        public SaveMetadata() { }

        public SaveMetadata(
            int          slot,
            SaveVersion  schemaVersion,
            string       label,
            SaveTrigger  trigger,
            DateTime     createdAtUtc,
            DateTime     modifiedAtUtc,
            TimeSpan     playTime)
        {
            this.slot               = slot;
            this.schemaVersion      = schemaVersion.Value;
            this.label              = label ?? string.Empty;
            this.trigger            = trigger.ToString();
            this.createdAtUtcTicks  = createdAtUtc.ToUniversalTime().Ticks;
            this.modifiedAtUtcTicks = modifiedAtUtc.ToUniversalTime().Ticks;
            this.playTimeTicks      = playTime.Ticks;
        }

        public SaveVersion Version      => new SaveVersion(schemaVersion < 1 ? 1 : schemaVersion);
        public DateTime    CreatedAtUtc  => new DateTime(createdAtUtcTicks,  DateTimeKind.Utc);
        public DateTime    ModifiedAtUtc => new DateTime(modifiedAtUtcTicks, DateTimeKind.Utc);
        public TimeSpan    PlayTime      => TimeSpan.FromTicks(playTimeTicks);

        public SaveTrigger ParsedTrigger
        {
            get
            {
                return Enum.TryParse(trigger, out SaveTrigger t)
                    ? t
                    : SaveTrigger.Manual;
            }
        }
    }
}
