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
        public const int MaxLevel = 150;
        public const int MaxStars = 5;
        /// <summary>Each headquarters level raises the hero level cap by this many levels.</summary>
        public const int LevelsPerHeadquartersLevel = 5;

        /// <summary>Highest hero level a headquarters of the given level allows (5 per level, never above MaxLevel, never below 1).</summary>
        public static int LevelCapFor(int headquartersLevel) => Math.Max(1, Math.Min(MaxLevel, headquartersLevel * LevelsPerHeadquartersLevel));

        /// <summary>The headquarters level a hero of the given level needs in order to level up further (the "requirement" shown on the hero screen).</summary>
        public static int HeadquartersLevelNeededFor(int heroLevel) => Math.Max(1, (Math.Max(1, heroLevel) / LevelsPerHeadquartersLevel) + 1);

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

        public static HeroStats StatsFor(HeroDefinition definition, int level, int stars) =>
            StatsFor(definition, level, stars, definition.starBonus);

        /// <summary>DZ-022: levels above this grow at a rarity share of the hero's levelGrowth (the 101-150 extension of the officer cap).</summary>
        public const int LateGrowthStartLevel = 100;

        /// <summary>
        /// DZ-022: share of levelGrowth a hero keeps per level above LateGrowthStartLevel. Higher rarity keeps more, so the
        /// rarity order measured at level 100 still holds at the 150 cap (HeroCombatBalanceTests "cap"). Design seed.
        /// </summary>
        public static double LateGrowthFactor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Mythic: return LateGrowthMythic;
                case Rarity.Legendary: return LateGrowthLegendary;
                case Rarity.Epic: return LateGrowthEpic;
                default: return LateGrowthRare;
            }
        }

        /// <summary>
        /// Measured with HeroCombatBalanceTests.SweepLateGrowthFactor (Logs/hero_late_growth_sweep.txt): any late growth lets the R
        /// front-line Marcus cross a survival threshold (share 0.1: 270 -> 391, above every SR), and SSR above 0.5 lets Viktor
        /// outgrow Engineer by more than a third. So R stats stop at level 100; SR/SSR keep half; UR keeps all.
        /// </summary>
        public const double LateGrowthRare = 0.0, LateGrowthEpic = 0.5, LateGrowthLegendary = 0.5, LateGrowthMythic = 1.0;

        internal static HeroStats StatsFor(HeroDefinition definition, int level, int stars, float starBonus) =>
            StatsFor(definition, level, stars, starBonus, LateGrowthFactor(definition.rarity));

        /// <summary>Stats with an explicit late-growth share (balance tools and tests); gameplay uses the rarity share.</summary>
        public static HeroStats StatsFor(HeroDefinition definition, int level, int stars, float starBonus, double lateGrowthFactor)
        {
            level = Math.Max(1, Math.Min(MaxLevel, level));
            stars = Math.Max(1, Math.Min(MaxStars, stars));
            int earlyLevels = Math.Min(level, LateGrowthStartLevel) - 1, lateLevels = Math.Max(0, level - LateGrowthStartLevel);
            double levelMultiplier = 1.0 + definition.levelGrowth * (earlyLevels + lateGrowthFactor * lateLevels);
            double multiplier = levelMultiplier * (1.0 + starBonus * (stars - 1));
            return new HeroStats
            {
                attack = (int)Math.Round(definition.baseAttack * multiplier),
                defense = (int)Math.Round(definition.baseDefense * multiplier),
                health = (int)Math.Round(definition.baseHealth * multiplier),
                leadership = (int)Math.Round(definition.baseLeadership * multiplier)
            };
        }

        public static HeroStats Add(HeroStats a, HeroStats b) => new HeroStats
        {
            attack = a.attack + b.attack,
            defense = a.defense + b.defense,
            health = a.health + b.health,
            leadership = a.leadership + b.leadership
        };

        public static long PowerOf(HeroStats stats)
        {
            double power = (stats.attack * 2.0 + stats.defense * 1.5 + stats.health / 5.0 + stats.leadership * 3.0) / 4.0;
            return (long)Math.Round(power);
        }

        public static long PowerFor(HeroDefinition definition, int level, int stars) => PowerOf(StatsFor(definition, level, stars));
    }
}
