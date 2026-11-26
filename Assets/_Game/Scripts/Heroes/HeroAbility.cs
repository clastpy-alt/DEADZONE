using System;

namespace Deadzone.Heroes
{
    /// <summary>Ability data only (no combat system yet). Texts come from Loc keys; 'value' is a percentage.</summary>
    [Serializable]
    public sealed class HeroAbility
    {
        public string abilityId;
        public string nameKey;
        public string descKey;
        public HeroAbilityKind kind;
        public HeroAbilityEffect effect;
        public float value;
        public float durationSeconds;
        public float cooldownSeconds;
        /// <summary>Stars the hero needs before the ability works (1 = from the start).</summary>
        public int requiredStars = 1;

        public bool IsUnlocked(int stars) => stars >= requiredStars;
    }
}
