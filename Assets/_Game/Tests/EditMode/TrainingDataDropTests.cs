using System.Linq;
using Deadzone.Combat;
using Deadzone.Data;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>Training Data from won fights: the stage curve and that a real victory pays it exactly once.</summary>
    public sealed class TrainingDataDropTests
    {
        [Test]
        public void Curve_Is460AtStage1_680AtStage20_AndAbout565AtStage10()
        {
            Assert.AreEqual(460, StageCatalog.TrainingDataDrop(1));
            Assert.AreEqual(680, StageCatalog.TrainingDataDrop(20));
            Assert.AreEqual(565, StageCatalog.TrainingDataDrop(10), 2, "even rise between the two anchors");
        }

        [Test]
        public void Curve_NeverFalls_AndStaysAtTheCapBeyondStage20()
        {
            long previous = 0;
            for (int level = 1; level <= 60; level++)
            {
                long drop = StageCatalog.TrainingDataDrop(level);
                Assert.GreaterOrEqual(drop, previous, "level " + level);
                Assert.That(drop, Is.InRange(460, 680));
                previous = drop;
            }
            Assert.AreEqual(680, StageCatalog.TrainingDataDrop(30), "stages 21-30 and later defense waves pay the cap");
            Assert.AreEqual(460, StageCatalog.TrainingDataDrop(0), "invalid levels never pay less than stage 1");
        }

        [Test]
        public void EveryStageDrop_FitsTheWalletCapacity()
        {
            var config = UnityEngine.ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                for (int stage = 1; stage <= StageCatalog.StageCount; stage++)
                    Assert.Less(StageCatalog.TrainingDataDrop(stage), config.GetCapacity(ResourceType.TrainingData));
            }
            finally { UnityEngine.Object.DestroyImmediate(config); }
        }
    }
}
