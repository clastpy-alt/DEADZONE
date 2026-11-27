using System.Collections;
using Deadzone.Buildings;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>PHASE 09.5 quality sample scene: loads without errors, Marcus patrols and animates, the HQ tiers switch.</summary>
    public sealed class QualitySamplePlayModeTests
    {
        [UnityTest]
        public IEnumerator QualitySampleScene_RunsMarcusPatrolAndHeadquartersTiers()
        {
            yield return SceneManager.LoadSceneAsync(QualitySampleController.SceneName);
            yield return null;
            var controller = Object.FindFirstObjectByType<QualitySampleController>();
            Assert.IsNotNull(controller, "controller in the scene");
            Assert.IsNotNull(controller.marcus);
            Assert.IsNotNull(controller.marcusAnimator.runtimeAnimatorController, "shared Humanoid controller");
            Assert.IsTrue(controller.marcusAnimator.isHuman, "Marcus_Q is a valid Humanoid");

            Vector3 start = controller.marcus.position;
            for (int i = 0; i < 90; i++) yield return null;
            Assert.Greater((controller.marcus.position - start).magnitude, 0.2f, "Marcus walks along the road");
            Assert.Greater(controller.marcusAnimator.GetFloat("Speed"), 0.1f, "the walk animation parameter is driven");

            Assert.IsNotNull(controller.headquarters);
            for (int tier = 1; tier <= BuildingVisualTiers.TierCount; tier++)
            {
                controller.headquarters.ShowTier(tier);
                Assert.AreEqual(tier, controller.headquarters.CurrentTier);
            }
            Assert.IsNotNull(Camera.main);
            Assert.IsTrue(Camera.main.orthographic, "the game's isometric camera");
        }
    }
}
