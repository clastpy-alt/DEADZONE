using System.Linq;
using Deadzone.Combat;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>DZ-023 layout rules: enemy line slots are even and stay in front of the camera rig.</summary>
    public sealed class BattlePresentationTests
    {
        [Test]
        public void LineSlots_AreSymmetric_AndInFrontOfOrigin()
        {
            var slots = BattlePresentationStage.LineSlots(5);
            Assert.AreEqual(5, slots.Count);
            float meanX = slots.Average(s => s.x);
            Assert.AreEqual(0f, meanX, 1e-3f);
            Assert.IsTrue(slots.All(s => s.z > 0f));
            Assert.Greater(slots[4].x, slots[0].x);
        }

        [Test]
        public void CapFor_QualityScalesCrowdSize()
        {
            Assert.Less(WorldMapZombieCrowd.CapFor(GraphicsQuality.Low), WorldMapZombieCrowd.CapFor(GraphicsQuality.High));
        }

        [Test]
        public void Session_WalkerCount_MatchesStageCatalog()
        {
            BattlePresentationSession.ResetForTests();
            int count = BattlePresentationSession.WalkerDisplayCount(StageCatalog.Get(4));
            Assert.Greater(count, 0);
            Assert.LessOrEqual(count, WorldMapZombieCrowd.CapFor(GraphicsQuality.High));
        }

        [Test]
        public void Stage_BuildsRuinedStreetSceneryBehindTheLine()
        {
            GameObject root = BattlePresentationStage.Build(4, out _, out WorldMapZombieCrowd crowd);
            try
            {
                int pieces = 0;
                bool hasDressingProps = false;
                foreach (Transform child in root.transform)
                {
                    if (child.name.StartsWith("Scenery")) pieces++;
                    if (child.name.StartsWith("Scenery_Prop")) hasDressingProps = true;
                }
                Assert.GreaterOrEqual(pieces, BattlePresentationStage.SceneryPieces,
                    "skyline, windows, rubble, barricades and the beacon are built");
                Assert.IsTrue(hasDressingProps, "the original Blender props dress the battle street too");
                foreach (Transform child in root.transform)
                    if (child.name.StartsWith("Scenery_Block"))
                        Assert.Greater(child.localPosition.z, 10f, "backdrop blocks sit behind the enemy line");
            }
            finally
            {
                crowd?.Dispose();
                Object.DestroyImmediate(root);
            }
        }
    }
}