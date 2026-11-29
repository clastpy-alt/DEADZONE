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
            if (assetRow == null || definition == null || !definition.IsHeadquarters) return assetRow;

            HeadquartersProgressionConfig.Level row = Config.GetLevel(level);
            if (row == null || level > HeadquartersProgressionConfig.MaxLevel) return assetRow;

            var merged = new BuildingLevelData
            {
                level = level,
                upgradeDurationSeconds = row.durationSeconds,
                powerContribution = row.headquartersPower,
                productionPerHour = assetRow.productionPerHour,
                storageCapacity = assetRow.storageCapacity
            };
            merged.upgradeCost.AddRange(row.cost);
            merged.requirements.AddRange(assetRow.requirements);
            return merged;
        }

        public static int HeadquartersLevel(BuildingManager buildings) =>
            buildings?.GetLevel("headquarters") ?? 0;

        public static int FacilityCapForHeadquarters(int hqLevel)
        {
            HeadquartersProgressionConfig.Level row = Config.GetLevel(Mathf.Clamp(hqLevel, 1, HeadquartersProgressionConfig.MaxLevel));
            return row?.facilityLevelCap ?? Mathf.Max(1, hqLevel);
        }
    }
}
