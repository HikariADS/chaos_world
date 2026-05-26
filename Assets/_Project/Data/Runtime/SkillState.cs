using System;
using System.Collections.Generic;

namespace ChaosWorld.Data.Runtime
{
    /// <summary>
    /// Skills the player has unlocked / currently equipped, plus available
    /// skill points to spend. Schema versioning lives in the Save module.
    /// </summary>
    [Serializable]
    public sealed class SkillState
    {
        public int                  SkillPoints      { get; }
        public IReadOnlyList<string> UnlockedSkillIds { get; }
        public IReadOnlyList<string> ActiveSkillIds   { get; }

        public SkillState(
            int                  skillPoints      = 0,
            IReadOnlyList<string> unlockedSkillIds = null,
            IReadOnlyList<string> activeSkillIds   = null)
        {
            SkillPoints      = skillPoints;
            UnlockedSkillIds = unlockedSkillIds ?? Array.Empty<string>();
            ActiveSkillIds   = activeSkillIds   ?? Array.Empty<string>();
        }

        public static readonly SkillState Empty = new SkillState();

        public SkillState With(
            int?                  skillPoints      = null,
            IReadOnlyList<string> unlockedSkillIds = null,
            IReadOnlyList<string> activeSkillIds   = null)
            => new SkillState(
                skillPoints      ?? SkillPoints,
                unlockedSkillIds ?? UnlockedSkillIds,
                activeSkillIds   ?? ActiveSkillIds);

        public override string ToString()
            => "Skills(points=" + SkillPoints +
               ", unlocked=" + UnlockedSkillIds.Count +
               ", active="   + ActiveSkillIds.Count + ")";
    }
}
