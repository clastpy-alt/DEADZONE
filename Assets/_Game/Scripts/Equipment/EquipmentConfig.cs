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

        [Tooltip("Share (0-100) of every resource spent on upgrades that a dismantled piece gives back.")]
        [Range(0, 100)] public int dismantleRefundPercent = 50;
        [Tooltip("Flat salvage a dismantled piece always yields, scaled by the rarity multiplier (perLevel is ignored).")]
        public List<CostLine> dismantleSalvage = new List<CostLine>
        {
            new CostLine { resource = ResourceType.Steel, baseAmount = 30 },
            new CostLine { resource = ResourceType.Gold, baseAmount = 5 }
        };

        public int MaxLevel => Mathf.Clamp(maxLevel, 1, AbsoluteMaxLevel);

        public float CostMultiplier(Rarity rarity)
        {
            int index = Mathf.Clamp((int)rarity - (int)Rarity.Rare, 0, 3);
            return rarityCostMultiplier != null && index < rarityCostMultiplier.Length ? Mathf.Max(0f, rarityCostMultiplier[index]) : 1f;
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
            return problems;
        }
    }
}
