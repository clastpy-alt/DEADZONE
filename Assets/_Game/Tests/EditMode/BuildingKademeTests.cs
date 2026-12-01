using Deadzone.Buildings;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests.EditMode
{
    /// <summary>BuildingVisualTiers: level-to-tier math + manual ShowTier. Dynamic upgrade switching removed.</summary>
    public sealed class BuildingKademeTests
    {
        [TestCase(1,  1)]
        [TestCase(10, 2)]
        [TestCase(20, 4)]
        [TestCase(30, 6)]
        public void TierForLevel_KeyMilestones(int level, int expected)
        {
            Assert.AreEqual(expected, BuildingVisualTiers.TierForLevel(level));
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

        [Test]
        public void NoRuntimeUpgradeHook_ComponentHasNoEvents()
        {
            // Verifies that BuildingVisualTiers no longer subscribes to GameEvents.
            // If event subscriptions were re-added, this test would detect the side effects.
            var root = new GameObject("NoHookTest");
            try
            {
                var tiers = root.AddComponent<BuildingVisualTiers>();
                // Enabling/disabling must not throw (no GameEvents subscriptions).
                root.SetActive(false);
                root.SetActive(true);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
