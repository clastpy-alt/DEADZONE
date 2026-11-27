using System;
using System.Collections.Generic;

namespace Deadzone.Heroes
{
    /// <summary>A hero the player owns (save data). Stats are never stored: they are derived from the definition, level and stars.</summary>
    [Serializable]
    public sealed class HeroInstanceData
    {
        public string heroId;
        public int level = 1;
        public int stars = 1;
        /// <summary>Experience inside the current level (0 .. XpToNext(level)).</summary>
        public long experience;
        public List<HeroSkillProgress> skills = new List<HeroSkillProgress>();

        public int SkillLevel(string abilityId) => skills?.Find(skill => skill.abilityId == abilityId)?.level ?? 1;
    }
}
