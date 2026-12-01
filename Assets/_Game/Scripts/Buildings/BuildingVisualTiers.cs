using UnityEngine;

namespace Deadzone.Buildings
{
    /// <summary>
    /// Static helper: level-to-tier mapping and manual tier switching for building models (PHASE 02.5).
    /// Dynamic tier switching on upgrade has been removed — buildings always keep their initial visual.
    /// Only ShowTier() calls from editor tools and QualitySample affect the groups at runtime.
    /// Building id, level, saves and colliders are never touched.
    /// </summary>
    public sealed class BuildingVisualTiers : MonoBehaviour
    {
        public const int TierCount = 7;
        public const int LevelsPerTier = 5;

        [SerializeField] private GameObject[] tierGroups;

        private int shownTier;

        /// <summary>Tier (1..7) that maps to a building level. Levels below 1 count as 1, above 35 as the last tier.</summary>
        public static int TierForLevel(int level)
        {
            if (level < 1) level = 1;
            return UnityEngine.Mathf.Clamp((level - 1) / LevelsPerTier + 1, 1, TierCount);
        }

        public int CurrentTier => shownTier;

        public void Configure(GameObject[] groups) => tierGroups = groups;

        /// <summary>Shows tiers 1..tier (additive) and hides the rest. Called once from MilitaryModelGenerator at build time.</summary>
        public void ShowTier(int tier)
        {
            shownTier = Mathf.Clamp(tier, 1, TierCount);
            if (tierGroups == null) return;
            for (int i = 0; i < tierGroups.Length; i++)
                if (tierGroups[i] != null) tierGroups[i].SetActive(i + 1 <= shownTier);
        }
    }
}
