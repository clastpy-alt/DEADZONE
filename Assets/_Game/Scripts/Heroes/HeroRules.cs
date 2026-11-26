using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;

namespace Deadzone.Heroes
{
    public struct HeroStats
    {
        public int attack;
        public int defense;
        public int health;
        public int leadership;
    }

    /// <summary>Pure hero formulas (no Unity state) so balance and tests share one source. All numbers are design seeds.</summary>
    public static class HeroRules
    {
        public const int MaxLevel = 100;
        public const int MaxStars = 5;

        /// <summary>Experience needed to go from 'level' to 'level + 1'; 0 at the maximum level.</summary>
        public static long XpToNext(int level)
        {
            if (level >= MaxLevel) return 0;
            level = Math.Max(1, level);
            long step = level - 1;
            return 100 + 50 * step + 2 * step * step;
        }

        /// <summary>Resources paid for one level-up (also requires a full experience bar).</summary>
        public static List<ResourceAmount> LevelUpCost(int level)
        {
            level = Math.Max(1, level);
            return new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Food, amount = 200 + 40L * level },
                new ResourceAmount { type = ResourceType.Steel, amount = 100 + 25L * level },
                new ResourceAmount { type = ResourceType.Gold, amount = 20 + 5L * level }
            };
        }

        /// <summary>Temporary experience source until missions/combat exist: pay resources, get a quarter of the current bar.</summary>
        public static List<ResourceAmount> TrainCost(int level)
        {
            level = Math.Max(1, level);
            return new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Food, amount = 100 + 20L * level },
                new ResourceAmount { type = ResourceType.Gold, amount = 10 + 2L * level }
            };
        }

        public static long TrainXp(int level)
        {
            long need = XpToNext(level);
            return need <= 0 ? 0 : Math.Max(25, (need + 3) / 4);
        }

        public static HeroStats StatsFor(HeroDefinition definition, int level, int stars)
        {
            level = Math.Max(1, Math.Min(MaxLevel, level));
            stars = Math.Max(1, Math.Min(MaxStars, stars));
            double multiplier = (1.0 + definition.levelGrowth * (level - 1)) * (1.0 + definition.starBonus * (stars - 1));
            return new HeroStats
            {
                attack = (int)Math.Round(definition.baseAttack * multiplier),
                defense = (int)Math.Round(definition.baseDefense * multiplier),
                health = (int)Math.Round(definition.baseHealth * multiplier),
                leadership = (int)Math.Round(definition.baseLeadership * multiplier)
            };
        }

        public static long PowerOf(HeroStats stats)
        {
            double power = (stats.attack * 2.0 + stats.defense * 1.5 + stats.health / 5.0 + stats.leadership * 3.0) / 4.0;
            return (long)Math.Round(power);
        }

        public static long PowerFor(HeroDefinition definition, int level, int stars) => PowerOf(StatsFor(definition, level, stars));
    }
}
