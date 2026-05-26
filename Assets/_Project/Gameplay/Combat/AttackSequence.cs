using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Combo chain primitive. A sequence of <see cref="AttackDefinition"/>s
    /// plus a chain window — the time after the current step ends during
    /// which the next step may be triggered. Pure state machine; the
    /// caller (gameplay system or AI driver) decides when to call
    /// <see cref="Advance"/>.
    ///
    /// Combat itself does **not** drive sequences automatically. Sequences
    /// exist so future systems can describe combos declaratively; combat
    /// only sees the resolved <see cref="AttackDefinition"/> at each step.
    /// </summary>
    public sealed class AttackSequence
    {
        public IReadOnlyList<AttackDefinition> Steps     { get; }
        public long                            ChainWindowTicks { get; }

        public int  CurrentIndex { get; private set; }
        public bool IsFinished   => CurrentIndex >= Steps.Count;

        public AttackDefinition Current => Steps[CurrentIndex];

        public AttackSequence(IReadOnlyList<AttackDefinition> steps, long chainWindowTicks)
        {
            if (steps == null || steps.Count == 0)
                throw new ArgumentException("sequence must contain at least one step", nameof(steps));
            if (chainWindowTicks < 0L)
                throw new ArgumentOutOfRangeException(nameof(chainWindowTicks), "must be non-negative");

            Steps            = steps;
            ChainWindowTicks = chainWindowTicks;
            CurrentIndex     = 0;
        }

        /// <summary>
        /// Move to the next step. Returns <c>true</c> if there was a next
        /// step, <c>false</c> if the sequence has finished.
        /// </summary>
        public bool Advance()
        {
            if (IsFinished) return false;
            CurrentIndex++;
            return !IsFinished;
        }

        public void Reset() => CurrentIndex = 0;

        public override string ToString()
            => "Sequence(step=" + CurrentIndex + "/" + Steps.Count +
               ", chain=" + ChainWindowTicks + "t)";
    }
}
