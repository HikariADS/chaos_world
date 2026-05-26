using System;
using ChaosWorld.Core.Events;
using ChaosWorld.Gameplay.Ending.Events;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Single entry point for the Ending module. Owns the portal
    /// lifecycle, the run-lock flag, and the <see cref="RunArchive"/>
    /// — all driven by the four spec methods (Spawn / Interact /
    /// GenerateSummary / Archive). The runtime is deliberately
    /// orchestration-light: each method does one thing, publishes one
    /// event, and returns. Bootstrap stitches the sequence together by
    /// subscribing to the four events.
    ///
    /// Determinism: no time, no <see cref="System.Random"/>, no
    /// floats. All inputs come from the caller; all outputs are
    /// immutable.
    ///
    /// "No save coupling": the archive lives in memory; persistence is
    /// a future Bootstrap + Save concern, not Ending's.
    /// </summary>
    public sealed class EndingRuntime
    {
        public const string DefaultPortalId = "ending.portal";

        private readonly EndingResolver _resolver;
        private readonly RunArchive     _archive;
        private readonly IEventBus      _bus; // may be null

        private EndingPortal _portal;       // EndingPortal.None until SpawnPortal succeeds
        private bool         _runLocked;    // flips true on first successful Interact

        public EndingRuntime(EndingResolver resolver, RunArchive archive, IEventBus bus = null)
        {
            _resolver  = resolver ?? throw new ArgumentNullException(nameof(resolver));
            _archive   = archive  ?? throw new ArgumentNullException(nameof(archive));
            _bus       = bus;
            _portal    = EndingPortal.None;
            _runLocked = false;
        }

        public EndingPortal CurrentPortal => _portal;
        public bool         IsRunLocked   => _runLocked;
        public int          ArchivedCount => _archive.Count;

        // -----------------------------------------------------------------
        // 1. SpawnPortal — final boss defeated.
        //    "spawn once, persist until used, ignore repeated interaction"
        // -----------------------------------------------------------------

        /// <summary>
        /// Spawn the portal. No-op (returns the existing portal) if one
        /// is already alive, or if the run has been locked.
        /// </summary>
        public EndingPortal SpawnPortal(EndingCondition condition, long timestampTicks)
        {
            if (_runLocked)                  return _portal;
            if (_portal.IsSpawned)           return _portal;

            _portal = new EndingPortal(
                portalId:          DefaultPortalId,
                condition:         condition,
                spawnedAtTicks:    timestampTicks,
                entered:           false,
                enteredByTargetId: null,
                enteredAtTicks:    0L);

            _bus?.Publish(new PortalSpawned(_portal.PortalId, condition, timestampTicks));
            return _portal;
        }

        // -----------------------------------------------------------------
        // 2. Interact — player walks into the portal. First call only.
        // -----------------------------------------------------------------

        /// <summary>
        /// Mark the portal as entered, lock the run, and publish
        /// <see cref="PortalEntered"/>. Returns <c>true</c> if the
        /// interaction was honoured (portal alive, first interaction);
        /// <c>false</c> otherwise (no portal, already entered, or
        /// already locked). Always idempotent on subsequent calls.
        /// </summary>
        public bool Interact(IRunTarget target, long timestampTicks)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (string.IsNullOrEmpty(target.RunTargetId))
                throw new ArgumentException("target.RunTargetId must be a non-empty string", nameof(target));

            if (!_portal.IsSpawned) return false;
            if (_portal.Entered)    return false;
            if (_runLocked)         return false;

            _portal = new EndingPortal(
                portalId:          _portal.PortalId,
                condition:         _portal.Condition,
                spawnedAtTicks:    _portal.SpawnedAtTicks,
                entered:           true,
                enteredByTargetId: target.RunTargetId,
                enteredAtTicks:    timestampTicks);
            _runLocked = true;

            _bus?.Publish(new PortalEntered(_portal.PortalId, target.RunTargetId, timestampTicks));
            return true;
        }

        // -----------------------------------------------------------------
        // 3. GenerateSummary — pure resolver call.
        // -----------------------------------------------------------------

        /// <summary>
        /// Build a <see cref="RunSummary"/> from <paramref name="source"/>
        /// and publish <see cref="RunCompleted"/>. The method does not
        /// require the portal to be entered or the run to be locked —
        /// those gates are Bootstrap's responsibility — but in the
        /// normal ending flow Bootstrap will only call this once, after
        /// a successful <see cref="Interact"/>.
        /// </summary>
        public RunSummary GenerateSummary(IRunSource source, long timestampTicks)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            RunSummary summary = _resolver.ResolveSummary(source, timestampTicks);
            _bus?.Publish(new RunCompleted(summary));
            return summary;
        }

        // -----------------------------------------------------------------
        // 4. Archive — append-only.
        // -----------------------------------------------------------------

        /// <summary>
        /// Append a summary to the archive and publish
        /// <see cref="ArchiveCreated"/>. Returns the index assigned to
        /// the new entry.
        /// </summary>
        public int Archive(RunSummary summary, long timestampTicks)
        {
            int index = _archive.Append(in summary);
            _bus?.Publish(new ArchiveCreated(index, summary, timestampTicks));
            return index;
        }

        // -----------------------------------------------------------------
        // Snapshot — defensive value-copy of the runtime view.
        // -----------------------------------------------------------------

        public RunSnapshot Snapshot(long timestampTicks)
            => new RunSnapshot(_portal, _runLocked, _archive.Count, timestampTicks);
    }
}
