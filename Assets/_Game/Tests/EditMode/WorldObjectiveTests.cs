using Deadzone.World;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>WM.07: one strategic objective per biome, saved capture progress and one-time ownership.</summary>
    public sealed class WorldObjectiveTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp()
        {
            WorldSettings.Reset();
            world = TestWorld.Create();
        }

        [TearDown]
        public void TearDown()
        {
            world.Cleanup();
            WorldSettings.Reset();
        }

        [Test]
        public void Objectives_CoverEveryBiome_Deterministically()
        {
            var first = new WorldObjectiveService(world.Data, () => { });
            Assert.AreEqual(WorldRegions.All.Length, first.Objectives.Count);
            foreach (WorldBiome biome in WorldRegions.All)
                Assert.IsNotNull(first.Get("objective_" + biome.ToString().ToLowerInvariant()));
            foreach (WorldObjectiveData objective in first.Objectives)
                Assert.IsTrue(WorldGrid.InBounds(objective.x, objective.y));
        }

        [Test]
        public void Contribution_CapturesExactlyOnce()
        {
            var objectives = new WorldObjectiveService(world.Data, () => { });
            string id = objectives.Objectives[0].objectiveId;
            Assert.IsFalse(objectives.Contribute(id, 1_000));
            Assert.AreEqual(1_000, objectives.Get(id).progress);
            Assert.IsTrue(objectives.Contribute(id, 10_000_000), "the required total captures it");
            Assert.AreEqual(WorldObjectiveService.Ours, objectives.Get(id).owner);
            Assert.AreEqual(objectives.Get(id).required, objectives.Get(id).progress);
            Assert.IsFalse(objectives.Contribute(id, 500), "captured objectives cannot be contributed again");
            Assert.AreEqual(1, objectives.OwnedCount());
        }

        [Test]
        public void Progress_SurvivesReload()
        {
            var objectives = new WorldObjectiveService(world.Data, () => { });
            string id = objectives.Objectives[1].objectiveId;
            objectives.Contribute(id, 1_234);
            objectives.Contribute(objectives.Objectives[2].objectiveId, WorldObjectiveService.RequiredPoints);

            TestWorld reloaded = world.Reload(0);
            try
            {
                var again = new WorldObjectiveService(reloaded.Data, () => { });
                Assert.AreEqual(1_234, again.Get(id).progress);
                Assert.AreEqual(1, again.OwnedCount());
            }
            finally { reloaded.Cleanup(); }
        }
    }
}
