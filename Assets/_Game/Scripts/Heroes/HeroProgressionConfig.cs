using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Heroes
{
    [CreateAssetMenu(menuName = "DEADZONE/Hero Progression", fileName = "HeroProgressionConfig")]
    public sealed class HeroProgressionConfig : ScriptableObject
    {
        public const string ResourceName = "HeroProgressionConfig";
        public const int MaxSkillLevel = 10;

        [Serializable]
        public struct Rank
        {
            public Rarity rarity;
            [Min(0)] public int weight;
            [Min(1)] public int duplicateShards;
            [Min(1)] public int unlockShards;

            public Rank(Rarity rarity, int weight, int duplicateShards, int unlockShards)
            {
                this.rarity = rarity;
                this.weight = weight;
                this.duplicateShards = duplicateShards;
                this.unlockShards = unlockShards;
            }
        }

        public Rank[] ranks =
        {
            new Rank(Rarity.Rare, 60, 10, 20),
            new Rank(Rarity.Epic, 30, 15, 40),
            new Rank(Rarity.Legendary, 9, 25, 60),
            new Rank(Rarity.Mythic, 1, 40, 100)
        };
        [Min(0)] public int dailyTicketReward = 1;
        [Min(0)] public int dailyLockedHeroShards = 5;
        public int[] starCosts = { 20, 40, 65, 100 };
        [Min(0f)] public float starBonus = 0.2f;
        [Min(1)] public int skillGoldPerLevel = 25;
        [Min(1)] public int skillHeroLevelsPerUpgrade = 2;
        [Min(0f)] public float skillBonusPerLevel = 0.10f;

        public Rank RankOf(Rarity rarity)
        {
            foreach (Rank rank in ranks)
                if (rank.rarity == rarity) return rank;
            return default;
        }

        public int StarCost(int stars) => stars >= 1 && stars < HeroRules.MaxStars && stars <= starCosts.Length
            ? starCosts[stars - 1] : 0;

        public int RequiredHeroLevel(int nextSkillLevel) => (nextSkillLevel - 1) * skillHeroLevelsPerUpgrade;
        public List<ResourceAmount> SkillCost(int nextSkillLevel) => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = (long)(nextSkillLevel - 1) * skillGoldPerLevel }
        };

        public float SkillValue(HeroAbility ability, int level) => ability.value * (1f + skillBonusPerLevel * (level - 1));

        public static HeroProgressionConfig Load()
        {
            HeroProgressionConfig config = Resources.Load<HeroProgressionConfig>(ResourceName);
            return config != null ? config : CreateInstance<HeroProgressionConfig>();
        }
    }
}
