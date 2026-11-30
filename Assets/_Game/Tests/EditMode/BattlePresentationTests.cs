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
    }
}