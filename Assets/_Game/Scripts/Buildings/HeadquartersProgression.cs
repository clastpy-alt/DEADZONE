using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using UnityEngine;

namespace Deadzone.Buildings
{
    /// <summary>Runtime bridge: V1 headquarters curve overlays asset rows 1–30 without removing legacy 31–35 data.</summary>
    public static class HeadquartersProgression
    {
        public const string ResourceName = "HeadquartersProgressionConfig";

        private static HeadquartersProgressionConfig cached;

        public static HeadquartersProgressionConfig Config
        {
            get
            {
                if (cached != null) return cached;
                cached = Resources.Load<HeadquartersProgressionConfig>(ResourceName);
                if (cached == null)
                {
                    cached = ScriptableObject.CreateInstance<HeadquartersProgressionConfig>();
                    cached.levels = HeadquartersProgressionConfig.BuildDraft();
                }
                return cached;
            }
        }

        public static void ResetCacheForTests() => cached = null;

        /// <summary>Maximum level new upgrades may reach (legacy saves may still be above this).</summary>
        public static int ActiveUpgradeCap(BuildingDefinition definition) =>
            definition != null && definition.IsHeadquarters ? HeadquartersProgressionConfig.MaxLevel : definition?.maxLevel ?? 0;

        public static BuildingLevelData ResolveLevelData(BuildingDefinition definition, int level)
        {
            BuildingLevelData assetRow = definition?.GetLevel(level);
            if (definition == null || !definition.IsHeadquarters || level < 1) return assetRow;

            // The V1 table is the source of truth for HQ 1-30 (asset rows are optional there). Legacy saves above the cap (HQ 31-35) keep their level
            // and get at least the HQ 30 power, so a migration never lowers a player's power.
            bool legacy = level > HeadquartersProgressionConfig.MaxLevel;
            HeadquartersProgressionConfig.Level row = Config.GetLevel(legacy ? HeadquartersProgressionConfig.MaxLevel : level);
            if (row == null) return assetRow;

            var merged = new BuildingLevelData
            {
                level = level,
                upgradeDurationSeconds = legacy ? assetRow?.upgradeDurationSeconds ?? 0 : row.durationSeconds,
                powerContribution = legacy ? Math.Max(assetRow?.powerContribution ?? 0, row.headquartersPower) : row.headquartersPower,
                productionPerHour = assetRow?.productionPerHour ?? 0,
                storageCapacity = assetRow?.storageCapacity ?? 0
            };
            if (legacy) { if (assetRow != null) merged.upgradeCost.AddRange(assetRow.upgradeCost); }
            else merged.upgradeCost.AddRange(row.cost);
            if (assetRow != null) merged.requirements.AddRange(assetRow.requirements);
            return merged;
        }

        public static int HeadquartersLevel(BuildingManager buildings) =>
            buildings?.GetLevel("headquarters") ?? 0;

        /// <summary>Officer (hero) level cap for an HQ level, from the V1 table. Legacy HQ 31-35 keep the 150 maximum; never below 1.</summary>
        public static int OfficerLevelCap(int hqLevel)
        {
            if (hqLevel < 1) return 1;
            HeadquartersProgressionConfig.Level row = Config.GetLevel(Mathf.Min(hqLevel, HeadquartersProgressionConfig.MaxLevel));
            int cap = row != null ? row.officerLevelCap : hqLevel * 5;
            return Mathf.Clamp(cap, 1, HeadquartersProgressionConfig.OfficerMaxLevel);
        }

        /// <summary>The V1 row for an HQ level (legacy 31-35 show the HQ 30 row). Null for level &lt; 1.</summary>
        public static HeadquartersProgressionConfig.Level Row(int hqLevel) =>
            hqLevel < 1 ? null : Config.GetLevel(Mathf.Min(hqLevel, HeadquartersProgressionConfig.MaxLevel));

        /// <summary>DZ-012 option C: largest army command bonus (HQ 30), applied to troop attack and defense. Heroes are not scaled.</summary>
        public const double MaxCommandBonus = 0.10;

        /// <summary>DZ-012 option C: troop attack multiplier from the officer attack of this HQ level (1.0 below HQ 1, at most 1.10 at HQ 30).</summary>
        public static double CommandAttackScale(int hqLevel) => CommandScale(hqLevel, r => r.officerAttack);

        /// <summary>DZ-012 option C: troop defense multiplier from the officer defense of this HQ level (1.0 below HQ 1, at most 1.10 at HQ 30).</summary>
        public static double CommandDefenseScale(int hqLevel) => CommandScale(hqLevel, r => r.officerDefense);

        private static double CommandScale(int hqLevel, System.Func<HeadquartersProgressionConfig.Level, long> stat)
        {
            HeadquartersProgressionConfig.Level row = Row(hqLevel), max = Row(HeadquartersProgressionConfig.MaxLevel);
            if (row == null || max == null || stat(max) <= 0) return 1.0;
            double share = Mathf.Clamp01((float)((double)stat(row) / stat(max)));
            return 1.0 + MaxCommandBonus * share;
        }

        public static int FacilityCapForHeadquarters(int hqLevel)
        {
            HeadquartersProgressionConfig.Level row = Config.GetLevel(Mathf.Clamp(hqLevel, 1, HeadquartersProgressionConfig.MaxLevel));
            return row?.facilityLevelCap ?? Mathf.Max(1, hqLevel);
        }
    }
}
