using System;

namespace ChaosWorld.Gameplay.Combat
{
    /// <summary>
    /// Output of <see cref="DamageSystem.Apply"/>. Captures only what
    /// downstream events need to know to publish themselves. Notably:
    /// remaining health is **not** in the result — callers that need the
    /// post-mutation HP read it directly from <c>DamageContext.Target.Health</c>.
    /// This keeps the result purely about "what happened to the swing"
    /// rather than mirroring entity state.
    /// </summary>
    [Serializable]
    public readonly struct DamageResult
    {
        public readonly string AttackerId;
        public readonly string TargetId;
        public readonly string AttackId;

        public readonly int RawDamage;
        public readonly int FinalDamage;

        public readonly bool IsCritical;
        public readonly bool WasIframed;
        public readonly bool WasParried;
        public readonly bool TargetDowned;

        public readonly long TimestampTicks;

        public DamageResult(
            string attackerId,
            string targetId,
            string attackId,
            int    rawDamage,
            int    finalDamage,
            bool   isCritical,
            bool   wasIframed,
            bool   wasParried,
            bool   targetDowned,
            long   timestampTicks)
        {
            AttackerId      = attackerId ?? string.Empty;
            TargetId        = targetId   ?? string.Empty;
            AttackId        = attackId   ?? string.Empty;
            RawDamage       = rawDamage;
            FinalDamage     = finalDamage;
            IsCritical      = isCritical;
            WasIframed      = wasIframed;
            WasParried      = wasParried;
            TargetDowned    = targetDowned;
            TimestampTicks  = timestampTicks;
        }

        /// <summary>True if the hit landed (not iframed, not parried, non-zero damage).</summary>
        public bool Connected => !WasIframed && !WasParried && FinalDamage > 0;

        public override string ToString()
            => "DmgRes(" + AttackerId + "→" + TargetId +
               " final=" + FinalDamage + "/" + RawDamage +
               (IsCritical    ? " crit"   : "") +
               (WasIframed    ? " iframe" : "") +
               (WasParried    ? " parry"  : "") +
               (TargetDowned  ? " DOWN"   : "") + ")";
    }
}
