using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Equipment
{
    /// <summary>
    /// Central balance data of the equipment system (levels, stat growth, upgrade costs). Loaded from Resources/EquipmentConfig;
    /// a missing asset falls back to the same defaults, so nothing else in the code holds a balance number.
    /// </summary>
    [CreateAssetMenu(menuName = "DEADZONE/Equipment Config", fileName = "EquipmentConfig")]
    public sealed class EquipmentConfig : ScriptableObject
    {
        public const string ResourcesName = "EquipmentConfig";
        /// <summary>Hard ceiling used by save repair (the config's own maxLevel is clamped to it).</summary>
        public const int AbsoluteMaxLevel = 50;

        [Serializable]
        public sealed class CostLine
        {
            public ResourceType resource;
            public long baseAmount;
            public long perLevel;
        }

        /// <summary>One reached step of a set: wearing at least 'pieces' pieces of the set adds these flat stats to the hero (steps add up).</summary>
        [Serializable]
        public sealed class SetTier
        {
            public int pieces;
            public int attack, defense, health, leadership;
        }

        [Serializable]
        public sealed class EquipmentSet
        {
            public string setId;
            public string nameKey;
            public List<SetTier> tiers = new List<SetTier>();
        }

        [Serializable]
        public sealed class CraftRecipe
        {
            public string recipeId;
            public string outputEquipmentId;
            [Tooltip("Crafting cost (perLevel is ignored).")]
            public List<CostLine> cost = new List<CostLine>();
        }

        [Range(1, AbsoluteMaxLevel)] public int maxLevel = AbsoluteMaxLevel;
        [Tooltip("Fraction of the base stats added per level above 1 (0.06 = +6% per level).")]
        public float statGrowthPerLevel = 0.06f;
        [Tooltip("Upgrade cost multipliers for R, SR, SSR, UR (in this order).")]
        public float[] rarityCostMultiplier = { 1f, 1.5f, 2f, 3f };
        [Tooltip("Cost of one upgrade from level L: (baseAmount + perLevel * L) * rarity multiplier.")]
        public List<CostLine> upgradeCost = new List<CostLine>
        {
            new CostLine { resource = ResourceType.Steel, baseAmount = 60, perLevel = 25 },
            new CostLine { resource = ResourceType.Gold, baseAmount = 10, perLevel = 5 }
        };

        [Tooltip("Equipment sets and their bonuses. A hero wearing 2 / 4 pieces of one set gets the matching steps on top of the pieces' own stats.")]
        public List<EquipmentSet> sets = new List<EquipmentSet>
        {
            new EquipmentSet
            {
                setId = "patrol", nameKey = "equip.set.patrol",
                tiers = new List<SetTier> { new SetTier { pieces = 2, defense = 10, health = 100 }, new SetTier { pieces = 4, attack = 15, defense = 15, leadership = 4 } }
            },
            new EquipmentSet
            {
                setId = "recon", nameKey = "equip.set.recon",
                tiers = new List<SetTier> { new SetTier { pieces = 2, attack = 20, leadership = 4 }, new SetTier { pieces = 4, attack = 40, health = 250, leadership = 10 } }
            }
        };

        [Tooltip("Share (0-100) of every resource spent on upgrades that a dismantled piece gives back.")]
        [Range(0, 100)] public int dismantleRefundPercent = 50;
        [Tooltip("Flat salvage a dismantled piece always yields, scaled by the rarity multiplier (perLevel is ignored).")]
        public List<CostLine> dismantleSalvage = new List<CostLine>
        {
            new CostLine { resource = ResourceType.Steel, baseAmount = 30 },
            new CostLine { resource = ResourceType.Gold, baseAmount = 5 }
        };

        [Tooltip("03.3.2 example recipes: pay resources once, receive a new equipment instance.")]
        public List<CraftRecipe> craftRecipes = new List<CraftRecipe>
        {
            new CraftRecipe
            {
                recipeId = "craft_gloves_field",
                outputEquipmentId = "gloves_field",
                cost = new List<CostLine>
                {
                    new CostLine { resource = ResourceType.Steel, baseAmount = 120 },
                    new CostLine { resource = ResourceType.Gold, baseAmount = 20 }
                }
            }
        };

        public int MaxLevel => Mathf.Clamp(maxLevel, 1, AbsoluteMaxLevel);

        public float CostMultiplier(Rarity rarity)
        {
            int index = Mathf.Clamp((int)rarity - (int)Rarity.Rare, 0, 3);
            return rarityCostMultiplier != null && index < rarityCostMultiplier.Length ? Mathf.Max(0f, rarityCostMultiplier[index]) : 1f;
        }

        public CraftRecipe GetRecipe(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId) || craftRecipes == null) return null;
            foreach (CraftRecipe recipe in craftRecipes)
                if (recipe != null && recipe.recipeId == recipeId) return recipe;
            return null;
        }

        /// <summary>Resources paid to craft with 'recipeId' (empty when unknown).</summary>
        public List<ResourceAmount> CraftCost(string recipeId)
        {
            CraftRecipe recipe = GetRecipe(recipeId);
            if (recipe == null || recipe.cost == null) return new List<ResourceAmount>();
            var result = new List<ResourceAmount>();
            foreach (CostLine line in recipe.cost)
            {
                if (line == null) continue;
                long amount = Math.Max(0L, line.baseAmount);
                if (amount > 0) result.Add(new ResourceAmount { type = line.resource, amount = amount });
            }
            result.Sort((a, b) => ((int)a.type).CompareTo((int)b.type));
            return result;
        }

        /// <summary>Resources paid for the upgrade 'level' -> 'level + 1'.</summary>
        public List<ResourceAmount> UpgradeCost(Rarity rarity, int level)
        {
            level = Mathf.Max(1, level);
            float multiplier = CostMultiplier(rarity);
            var result = new List<ResourceAmount>();
            foreach (CostLine line in upgradeCost)
            {
                if (line == null) continue;
                long amount = (long)Math.Round((line.baseAmount + line.perLevel * (double)level) * multiplier);
                if (amount > 0) result.Add(new ResourceAmount { type = line.resource, amount = amount });
            }
            return result;
        }

        /// <summary>
        /// What dismantling a piece of 'rarity' at 'level' returns: the rarity-scaled flat salvage plus dismantleRefundPercent of every upgrade
        /// already paid (levels 1 to level-1), rounded down per resource and merged by type.
        /// </summary>
        public List<ResourceAmount> DismantleRefund(Rarity rarity, int level)
        {
            level = Mathf.Clamp(level, 1, AbsoluteMaxLevel);
            var totals = new Dictionary<ResourceType, long>();
            void Add(ResourceType type, long amount) { if (amount > 0) totals[type] = (totals.TryGetValue(type, out long now) ? now : 0) + amount; }

            float multiplier = CostMultiplier(rarity);
            if (dismantleSalvage != null)
                foreach (CostLine line in dismantleSalvage)
                    if (line != null) Add(line.resource, (long)Math.Round(line.baseAmount * (double)multiplier));

            int percent = Mathf.Clamp(dismantleRefundPercent, 0, 100);
            var spent = new Dictionary<ResourceType, long>();
            for (int from = 1; from < level; from++)
                foreach (ResourceAmount paid in UpgradeCost(rarity, from))
                    spent[paid.type] = (spent.TryGetValue(paid.type, out long now) ? now : 0) + paid.amount;
            foreach (KeyValuePair<ResourceType, long> entry in spent) Add(entry.Key, entry.Value * percent / 100);

            var result = new List<ResourceAmount>();
            foreach (KeyValuePair<ResourceType, long> entry in totals) result.Add(new ResourceAmount { type = entry.Key, amount = entry.Value });
            result.Sort((a, b) => ((int)a.type).CompareTo((int)b.type));
            return result;
        }

        public EquipmentSet GetSet(string setId)
        {
            if (string.IsNullOrEmpty(setId) || sets == null) return null;
            foreach (EquipmentSet set in sets) if (set != null && set.setId == setId) return set;
            return null;
        }

        /// <summary>Flat stats of every step of the set that 'worn' pieces reach (steps add up).</summary>
        public Deadzone.Heroes.HeroStats SetBonus(EquipmentSet set, int worn)
        {
            Deadzone.Heroes.HeroStats total = default;
            if (set == null || set.tiers == null) return total;
            foreach (SetTier tier in set.tiers)
            {
                if (tier == null || tier.pieces < 2 || worn < tier.pieces) continue;
                total.attack += tier.attack; total.defense += tier.defense; total.health += tier.health; total.leadership += tier.leadership;
            }
            return total;
        }

        /// <summary>Multiplier applied to an item's base stats at 'level'.</summary>
        public double LevelMultiplier(int level) => 1.0 + statGrowthPerLevel * (Mathf.Clamp(level, 1, AbsoluteMaxLevel) - 1);

        public static EquipmentConfig Load()
        {
            EquipmentConfig config = Resources.Load<EquipmentConfig>(ResourcesName);
            return config != null ? config : CreateInstance<EquipmentConfig>();
        }

        public List<string> Validate()
        {
            var problems = new List<string>();
            if (maxLevel < 1 || maxLevel > AbsoluteMaxLevel) problems.Add($"maxLevel must be 1..{AbsoluteMaxLevel}");
            if (statGrowthPerLevel < 0f) problems.Add("negative statGrowthPerLevel");
            if (rarityCostMultiplier == null || rarityCostMultiplier.Length != 4) problems.Add("rarityCostMultiplier needs 4 entries (R, SR, SSR, UR)");
            if (upgradeCost == null || upgradeCost.Count == 0) problems.Add("no upgradeCost lines");
            if (dismantleRefundPercent < 0 || dismantleRefundPercent > 100) problems.Add("dismantleRefundPercent must be 0..100");
            var recipeIds = new HashSet<string>();
            if (craftRecipes != null)
                foreach (CraftRecipe recipe in craftRecipes)
                {
                    if (recipe == null || string.IsNullOrEmpty(recipe.recipeId)) { problems.Add("a craft recipe without an id"); continue; }
                    if (!recipeIds.Add(recipe.recipeId)) problems.Add("duplicate craft recipe id " + recipe.recipeId);
                    if (string.IsNullOrEmpty(recipe.outputEquipmentId)) problems.Add("recipe " + recipe.recipeId + " has no output");
                    if (recipe.cost == null || recipe.cost.Count == 0) problems.Add("recipe " + recipe.recipeId + " has no cost");
                }
            var ids = new HashSet<string>();
            if (sets != null)
                foreach (EquipmentSet set in sets)
                {
                    if (set == null || string.IsNullOrEmpty(set.setId)) { problems.Add("a set without an id"); continue; }
                    if (!ids.Add(set.setId)) problems.Add("duplicate set id " + set.setId);
                    if (set.tiers == null || set.tiers.Count == 0) { problems.Add("set " + set.setId + " has no tiers"); continue; }
                    int previous = 1;
                    foreach (SetTier tier in set.tiers)
                    {
                        if (tier == null || tier.pieces <= previous || tier.pieces > 6) problems.Add("set " + set.setId + ": tiers must ask for 2..6 pieces in rising order");
                        else previous = tier.pieces;
                        if (tier != null && (tier.attack < 0 || tier.defense < 0 || tier.health < 0 || tier.leadership < 0)) problems.Add("set " + set.setId + ": negative bonus");
                    }
                }
            return problems;
        }
    }
}