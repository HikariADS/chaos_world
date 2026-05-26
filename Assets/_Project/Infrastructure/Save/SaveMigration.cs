using System;
using System.Collections.Generic;
using ChaosWorld.Core.Save;

namespace ChaosWorld.Infrastructure.Save
{
    /// <summary>
    /// Single migration step: bring a snapshot from <see cref="FromVersion"/>
    /// to <see cref="ToVersion"/> in-place.
    ///
    /// Steps must be pure functions of their input — no I/O, no clocks.
    /// </summary>
    public interface ISaveMigrationStep
    {
        SaveVersion FromVersion { get; }
        SaveVersion ToVersion   { get; }

        void Apply(SaveSnapshot snapshot);
    }

    /// <summary>
    /// Ordered pipeline of migration steps. Empty by default — v1 is the
    /// baseline and no migrations have been required yet. Steps are added
    /// when a future schema change is introduced.
    /// </summary>
    public sealed class SaveMigration
    {
        private readonly List<ISaveMigrationStep> _steps = new List<ISaveMigrationStep>();

        public SaveVersion Target { get; }

        public SaveMigration(SaveVersion target)
        {
            Target = target;
        }

        public SaveMigration AddStep(ISaveMigrationStep step)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            if (step.ToVersion <= step.FromVersion)
                throw new ArgumentException(
                    "ToVersion must be greater than FromVersion", nameof(step));
            _steps.Add(step);
            return this;
        }

        public IReadOnlyList<ISaveMigrationStep> Steps => _steps;

        /// <summary>
        /// Applies steps in order until the snapshot reaches <see cref="Target"/>.
        /// Throws if no path exists from the snapshot's current version to the target.
        /// </summary>
        public void Migrate(SaveSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            var current = new SaveVersion(snapshot.schemaVersion <= 0 ? 1 : snapshot.schemaVersion);

            while (current < Target)
            {
                var step = FindStep(current);
                if (step == null)
                    throw new InvalidOperationException(
                        $"no migration step registered from {current} (target {Target})");
                step.Apply(snapshot);
                current = step.ToVersion;
                snapshot.schemaVersion = current.Value;
                if (snapshot.metadata != null)
                    snapshot.metadata.schemaVersion = current.Value;
            }
        }

        private ISaveMigrationStep FindStep(SaveVersion from)
        {
            foreach (var step in _steps)
                if (step.FromVersion == from)
                    return step;
            return null;
        }
    }
}
