using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// A single in-flight attack instance. Pure phase tracker + per-target
    /// dedup. Owns no damage, no event publishing.
    /// <see cref="CombatRuntime"/> orchestrates everything around it; this
    /// class just answers "what phase am I in?" and "have I already hit X?".
    ///
    /// Duplicate-hit prevention model:
    ///   - The Active phase may span multiple ticks. <see cref="CombatRuntime"/>
    ///     can re-evaluate the hitbox on each <c>AdvanceTicks</c> call.
    ///   - For each target a swing connects with, the caller records it via
    ///     <see cref="MarkTargetResolved"/>. Subsequent ticks skip targets
    ///     already in <see cref="ResolvedTargets"/>.
    ///   - The set exists purely to gate duplicate damage; it carries no
    ///     telemetry semantics.
    /// </summary>
    public sealed class AttackRuntime
    {
        public IAttacker        Attacker   { get; }
        public AttackDefinition Definition { get; }
        public long             StartedAtTicks { get; }

        public AttackPhase Phase       { get; private set; }
        public long        ElapsedTicks { get; private set; }

        private readonly HashSet<string> _resolvedTargets =
            new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Target ids this attack has already interacted with (hit, iframed, or parried).</summary>
        public IReadOnlyCollection<string> ResolvedTargets => _resolvedTargets;

        public AttackRuntime(IAttacker attacker, in AttackDefinition definition, long startedAtTicks)
        {
            Attacker       = attacker ?? throw new ArgumentNullException(nameof(attacker));
            Definition     = definition;
            StartedAtTicks = startedAtTicks;
            Phase          = definition.WindupTicks > 0L
                                ? AttackPhase.Windup
                                : AttackPhase.Active;
            ElapsedTicks   = 0L;
        }

        public bool IsDone => Phase == AttackPhase.Done;

        /// <summary>True if <paramref name="targetId"/> has already been resolved by this attack.</summary>
        public bool HasResolvedTarget(string targetId)
            => targetId != null && _resolvedTargets.Contains(targetId);

        /// <summary>
        /// Record that <paramref name="targetId"/> has been processed by this
        /// attack. Returns <c>true</c> if this is the first time the target
        /// was marked; <c>false</c> if it was already in the set.
        /// </summary>
        public bool MarkTargetResolved(string targetId)
        {
            if (targetId == null) throw new ArgumentNullException(nameof(targetId));
            return _resolvedTargets.Add(targetId);
        }

        /// <summary>
        /// Advance the elapsed time by <paramref name="ticks"/> and update
        /// <see cref="Phase"/> accordingly. Idempotent on <see cref="AttackPhase.Done"/>.
        /// </summary>
        public void AdvanceTicks(long ticks)
        {
            if (ticks < 0L) throw new ArgumentOutOfRangeException(nameof(ticks), "must be non-negative");
            if (Phase == AttackPhase.Done) return;

            ElapsedTicks += ticks;
            Phase = ComputePhase(ElapsedTicks, Definition);
        }

        /// <summary>Force the attack into <see cref="AttackPhase.Done"/> (e.g. on interrupt / parry stagger).</summary>
        public void Cancel()
        {
            Phase = AttackPhase.Done;
        }

        private static AttackPhase ComputePhase(long elapsed, in AttackDefinition d)
        {
            if (elapsed < d.WindupTicks)                                   return AttackPhase.Windup;
            if (elapsed < d.WindupTicks + d.ActiveTicks)                   return AttackPhase.Active;
            if (elapsed < d.WindupTicks + d.ActiveTicks + d.RecoveryTicks) return AttackPhase.Recovery;
            return AttackPhase.Done;
        }

        public override string ToString()
            => "Atk[" + Definition.Id + " by " + Attacker.AttackerId +
               " " + Phase + " t=" + ElapsedTicks + "/" + Definition.TotalTicks +
               " resolved=" + _resolvedTargets.Count + "]";
    }
}
