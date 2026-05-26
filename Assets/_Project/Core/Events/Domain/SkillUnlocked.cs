using System;

namespace ChaosWorld.Core.Events.Domain
{
    [Serializable]
    public readonly struct SkillUnlocked : IEvent
    {
        public readonly string SkillId;
        public readonly int    SkillTier;
        public readonly string UnlockedById;

        public SkillUnlocked(string skillId, int skillTier, string unlockedById)
        {
            SkillId      = skillId      ?? string.Empty;
            SkillTier    = skillTier;
            UnlockedById = unlockedById ?? string.Empty;
        }

        public override string ToString()
            => "SkillUnlocked(skill=" + SkillId + ", tier=" + SkillTier + ", by=" + UnlockedById + ")";
    }
}
