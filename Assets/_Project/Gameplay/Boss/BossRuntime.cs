using System;
using System.Collections.Generic;
using ChaosWorld.Core.Events;
using ChaosWorld.Core.Events.Domain;
using ChaosWorld.Gameplay.Boss.Events;

namespace ChaosWorld.Gameplay.Boss
{
    /// <summary>
    /// Façade for the Boss module. Owns the per-target
    /// <see cref="BossEncounter"/> registry, drives phase advancement,
    /// publishes lifecycle events, and exposes the
    /// <see cref="BossResolver"/> for echo-boss generation.
    ///
    /// What it does **not** do:
    ///   - Track HP or damage. Phases are advanced explicitly via
    ///     <see cref="AdvancePhase"/>; the caller (Bootstrap, bridging
    ///     Combat's damage events) decides when a threshold has been
    ///     crossed. <see cref="BossPhase.HealthThresholdPercent"/> is
    ///     a *declarative hint* for that caller, not state Boss reads.
    ///   - Reference Combat, Weapon, or World types. The Combat
    ///     handoff (boss attacks) is a future Bootstrap concern: a
    ///     bridge translates <see cref="BossEncounter.CurrentBehavior"/>
    ///     + the active phase's multipliers into a Combat attack
    ///     request.
    ///   - Persist anything. <see cref="BossMemory"/> is an *input* and
    ///     is taken at <see cref="StartEncounter"/>.
    /// </summary>
    public sealed class BossRuntime
    {
        private readonly IEventBus    _bus;
        private readonly BossResolver _resolver;

        private readonly Dictionary<string, BossEncounter> _active =
            new Dictionary<string, BossEncounter>(StringComparer.Ordinal);

        public BossRuntime(IEventBus bus, BossResolver resolver = null)
        {
            _bus      = bus      ?? throw new ArgumentNullException(nameof(bus));
            _resolver = resolver ?? new BossResolver();
        }

        /// <summary>Read-only view of currently active encounters keyed by target Id.</summary>
        public IReadOnlyDictionary<string, BossEncounter> Active => _active;

        /// <summary>Resolver instance the runtime uses for reward + echo-boss generation.</summary>
        public BossResolver Resolver => _resolver;

        // -----------------------------------------------------------------
        // Lookup
        // -----------------------------------------------------------------

        public BossEncounter GetEncounter(IBossTarget target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            return _active.TryGetValue(target.TargetId, out var e) ? e : null;
        }

        // -----------------------------------------------------------------
        // StartEncounter
        // -----------------------------------------------------------------

        /// <summary>
        /// Begin a new encounter for <paramref name="target"/> against
        /// <paramref name="boss"/>. Replaces any existing encounter for
        /// the same target (the old one is dropped without a completion
        /// event — the caller asked for a hard reset).
        ///
        /// Publishes <see cref="BossEncounterStarted"/> on success.
        /// </summary>
        public BossEncounter StartEncounter(
            IBoss          boss,
            IBossTarget    target,
            in BossMemory  memory,
            long           timestampTicks)
        {
            if (boss   == null)                       throw new ArgumentNullException(nameof(boss));
            if (target == null)                       throw new ArgumentNullException(nameof(target));
            if (string.IsNullOrEmpty(target.TargetId)) throw new ArgumentException("target.TargetId must be non-empty", nameof(target));

            var encounter = new BossEncounter(boss, target, in memory, timestampTicks);
            _active[target.TargetId] = encounter;

            _bus.Publish(new BossEncounterStarted(
                bossId:            boss.Definition.Id,
                targetId:          target.TargetId,
                totalPhases:       boss.Definition.Phases.Count,
                openingPhaseId:    encounter.CurrentPhase.Id,
                openingBehaviorId: encounter.CurrentBehavior.Id,
                timestampTicks:    timestampTicks));

            return encounter;
        }

        // -----------------------------------------------------------------
        // AdvancePhase
        // -----------------------------------------------------------------

        /// <summary>
        /// Move the active encounter for <paramref name="target"/> into
        /// its next phase. Returns <c>true</c> if a transition happened.
        /// Returns <c>false</c> if there is no active encounter, the
        /// encounter is already completed, or it is already on the final
        /// phase.
        ///
        /// Publishes <see cref="BossPhaseAdvanced"/> on success only.
        /// </summary>
        public bool AdvancePhase(IBossTarget target, long timestampTicks)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (!_active.TryGetValue(target.TargetId, out var e)) return false;
            if (e.IsCompleted)  return false;

            int    prevIndex = e.CurrentPhaseIndex;
            string prevId    = e.CurrentPhase.Id;
            if (!e.Advance(timestampTicks)) return false;

            _bus.Publish(new BossPhaseAdvanced(
                bossId:             e.Boss.Definition.Id,
                targetId:           target.TargetId,
                previousPhaseIndex: prevIndex,
                previousPhaseId:    prevId,
                currentPhaseIndex:  e.CurrentPhaseIndex,
                currentPhaseId:     e.CurrentPhase.Id,
                currentBehaviorId:  e.CurrentBehavior.Id,
                timestampTicks:     timestampTicks));

            return true;
        }

        // -----------------------------------------------------------------
        // Complete
        // -----------------------------------------------------------------

        /// <summary>
        /// Mark the active encounter for <paramref name="target"/> as
        /// resolved successfully and remove it from the active registry.
        /// Returns the deterministic <see cref="BossReward"/> derived
        /// from the encounter's stored <see cref="BossMemory"/>, or
        /// <c>null</c> if there was no active encounter / it was already
        /// completed.
        ///
        /// Publishes both <see cref="BossEncounterCompleted"/>
        /// (module-internal, carries the reward) and the cross-cutting
        /// <see cref="Core.Events.Domain.BossDefeated"/> (Core-level —
        /// other modules already listen for this).
        /// </summary>
        public BossReward? Complete(IBossTarget target, long timestampTicks)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (!_active.TryGetValue(target.TargetId, out var e)) return null;
            if (e.IsCompleted) return null;

            e.MarkComplete(timestampTicks);
            _active.Remove(target.TargetId);

            var memory = e.Memory;
            var reward = _resolver.ResolveReward(
                bossId:         e.Boss.Definition.Id,
                memory:         in memory,
                timestampTicks: timestampTicks);

            long duration = timestampTicks - e.StartedAtTicks;
            if (duration < 0L) duration = 0L;

            _bus.Publish(new BossEncounterCompleted(
                bossId:          e.Boss.Definition.Id,
                targetId:        target.TargetId,
                weaponProfileId: reward.WeaponProfileId,
                score:           reward.Score,
                durationTicks:   duration,
                timestampTicks:  timestampTicks));

            // The Core-level event predates Boss; publish it too so
            // existing subscribers (telemetry / achievements) don't need
            // to know about the Boss module.
            _bus.Publish(new BossDefeated(
                bossId:      e.Boss.Definition.Id,
                duration:    TimeSpan.FromTicks(duration),
                damageTaken: (int)Math.Min(memory.DamageTaken, int.MaxValue),
                deathCount:  0));

            return reward;
        }

        // -----------------------------------------------------------------
        // GenerateEchoBoss
        // -----------------------------------------------------------------

        /// <summary>
        /// Pure forwarder to <see cref="BossResolver.GenerateEchoBoss"/>.
        /// Exposed on the runtime so Bootstrap doesn't need to know that
        /// echo-boss assembly is a resolver concern (it's still
        /// implemented there for testability).
        ///
        /// Returns a <see cref="BossEcho"/> with three peer fields —
        /// a static <see cref="BossBehavior"/>, a normalized
        /// <see cref="BossAdaptation"/>, and a weapon-profile Id string.
        /// </summary>
        public BossEcho GenerateEchoBoss(string id, in BossMemory memory)
            => _resolver.GenerateEchoBoss(id, in memory);
    }
}
