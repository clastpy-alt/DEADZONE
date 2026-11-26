using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.Heroes
{
    /// <summary>All hero definitions. Loaded from Resources/HeroDatabase.</summary>
    [CreateAssetMenu(menuName = "DEADZONE/Hero Database", fileName = "HeroDatabase")]
    public sealed class HeroDatabase : ScriptableObject
    {
        public const string ResourcesName = "HeroDatabase";

        public List<HeroDefinition> definitions = new List<HeroDefinition>();

        private Dictionary<string, HeroDefinition> index;

        public HeroDefinition Get(string heroId)
        {
            if (string.IsNullOrEmpty(heroId)) return null;
            if (index == null || index.Count != definitions.Count) Rebuild();
            index.TryGetValue(heroId, out HeroDefinition definition);
            return definition;
        }

        public void Rebuild()
        {
            index = new Dictionary<string, HeroDefinition>();
            foreach (HeroDefinition definition in definitions)
            {
                if (definition != null && !string.IsNullOrEmpty(definition.heroId)) index[definition.heroId] = definition;
            }
        }

        public static HeroDatabase Load()
        {
            HeroDatabase database = Resources.Load<HeroDatabase>(ResourcesName);
            if (database == null)
            {
                Debug.LogWarning("[HeroDatabase] Resources/HeroDatabase not found. Run Tools > DEADZONE > Generate Hero Data.");
                database = CreateInstance<HeroDatabase>();
            }
            return database;
        }

        /// <summary>One message per data problem; empty means valid. Used by tests and Tools > DEADZONE > Validate Heroes.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            var ids = new HashSet<string>();
            foreach (HeroDefinition hero in definitions)
            {
                if (hero == null) { problems.Add("null hero entry"); continue; }
                if (string.IsNullOrEmpty(hero.heroId)) { problems.Add($"{hero.name}: empty heroId"); continue; }
                if (!ids.Add(hero.heroId)) problems.Add($"{hero.heroId}: duplicate heroId");
                if (string.IsNullOrEmpty(hero.nameKey)) problems.Add($"{hero.heroId}: no nameKey");
                if (hero.baseAttack <= 0 || hero.baseDefense <= 0 || hero.baseHealth <= 0 || hero.baseLeadership <= 0) problems.Add($"{hero.heroId}: base stats must be positive");
                if (hero.levelGrowth < 0f || hero.starBonus < 0f) problems.Add($"{hero.heroId}: negative growth");
                if (hero.rarity < Deadzone.Data.Rarity.Rare) problems.Add($"{hero.heroId}: hero rarity must be R, SR, SSR or UR");

                var abilityIds = new HashSet<string>();
                foreach (HeroAbility ability in hero.abilities)
                {
                    if (ability == null || string.IsNullOrEmpty(ability.abilityId)) { problems.Add($"{hero.heroId}: ability without id"); continue; }
                    if (!abilityIds.Add(ability.abilityId)) problems.Add($"{hero.heroId}: duplicate ability {ability.abilityId}");
                    if (ability.requiredStars < 1 || ability.requiredStars > HeroRules.MaxStars) problems.Add($"{hero.heroId}/{ability.abilityId}: requiredStars out of range");
                    if (ability.kind == HeroAbilityKind.Active && ability.cooldownSeconds <= 0f) problems.Add($"{hero.heroId}/{ability.abilityId}: active ability needs a cooldown");
                }
            }
            return problems;
        }
    }
}
