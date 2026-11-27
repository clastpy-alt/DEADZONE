using System.Collections.Generic;
using Deadzone.Data;
using UnityEngine;

namespace Deadzone.Heroes
{
    /// <summary>Static design data of one hero. Player progress lives in HeroInstanceData (save), never here.</summary>
    [CreateAssetMenu(menuName = "DEADZONE/Hero Definition", fileName = "Hero")]
    public sealed class HeroDefinition : ScriptableObject
    {
        public string heroId;
        public string nameKey;
        public string descKey;
        public HeroClass heroClass;
        /// <summary>Hero ranks: Rare = R, Epic = SR, Legendary = SSR, Mythic = UR (see RarityStyle.HeroCode).</summary>
        public Rarity rarity = Rarity.Rare;
        /// <summary>Portrait shown in the hero detail panel.</summary>
        public Sprite portrait;
        /// <summary>Square avatar for the hero list. Falls back to the portrait.</summary>
        public Sprite avatar;
        public GameObject modelPrefab;
        public Color portraitColor = new Color(0.27f, 0.34f, 0.27f, 1f);
        public bool startsOwned = true;

        [Header("Base stats (level 1, 1 star)")]
        public int baseAttack = 50;
        public int baseDefense = 50;
        public int baseHealth = 800;
        public int baseLeadership = 30;

        [Header("Growth")]
        [Tooltip("Fraction added per level above 1 (0.05 = +5% of the base per level).")]
        public float levelGrowth = 0.05f;
        [Tooltip("Fraction added per star above 1.")]
        public float starBonus = 0.2f;

        public List<HeroAbility> abilities = new List<HeroAbility>();

        public string ClassKey
        {
            get
            {
                switch (heroClass)
                {
                    case HeroClass.Sniper: return "hero.class.sniper";
                    case HeroClass.HeavyWeapons: return "hero.class.heavy";
                    case HeroClass.Medic: return "hero.class.medic";
                    case HeroClass.Engineer: return "hero.class.engineer";
                    case HeroClass.DroneOperator: return "hero.class.drone";
                    default: return "hero.class.infantry";
                }
            }
        }

        public HeroStats GetStats(int level, int stars) => HeroRules.StatsFor(this, level, stars);
        public long GetPower(int level, int stars) => HeroRules.PowerFor(this, level, stars);
    }
}
