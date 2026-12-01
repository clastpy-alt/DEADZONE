using Deadzone.Buildings;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests.EditMode
{
    /// <summary>GFX-009: üs bina kademeleri — normal kamerada silüet ayırt edilebilirliği, bina kimliği ve collider korunur.</summary>
    public sealed class BuildingKademeTests
    {
        [TestCase(1, 1)]
        [TestCase(10, 2)]
        [TestCase(20, 4)]
        [TestCase(30, 6)]
        public void TierForLevel_KeyMilestones_MustDiffer(int level, int expectedTier)
        {
            Assert.AreEqual(expectedTier, BuildingVisualTiers.TierForLevel(level), "milestone level " + level);
        }

        [Test]
        public void TierLevels_MilestonesMustShowDifferentTiers()
        {
            int[] milestones = { BuildingVisualTiers.TierForLevel(1), BuildingVisualTiers.TierForLevel(10),
                                 BuildingVisualTiers.TierForLevel(20), BuildingVisualTiers.TierForLevel(30) };
            for (int i = 1; i < milestones.Length; i++)
                Assert.Greater(milestones[i], milestones[i - 1], "milestone tiers must advance");
        }

        [Test]
        public void ShowTier_ActivatesExactlySelectedTier()
        {
            var root = new GameObject("KademeTest");
            try
            {
                var groups = new GameObject[BuildingVisualTiers.TierCount];
                for (int i = 0; i < groups.Length; i++) groups[i] = new GameObject("Tier" + (i + 1));
                var tiers = root.AddComponent<BuildingVisualTiers>();
                tiers.Configure(groups);
                tiers.ShowTier(4);
                for (int i = 0; i < groups.Length; i++)
                    Assert.AreEqual(i < 4, groups[i].activeSelf, "tier " + (i + 1) + " at tier 4");
                Assert.AreEqual(4, tiers.CurrentTier);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
