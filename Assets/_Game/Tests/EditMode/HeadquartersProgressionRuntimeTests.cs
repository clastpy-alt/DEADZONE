using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class HeadquartersProgressionRuntimeTests
    {
        [TearDown]
        public void TearDown() => HeadquartersProgression.ResetCacheForTests();

        [Test]
        public void HeadquartersUpgradeStopsAtThirtyEvenWhenAssetMaxIsHigher()
        {
            var def = ScriptableObject.CreateInstance<BuildingDefinition>();
            def.buildingId = "headquarters";
            def.type = BuildingType.Headquarters;
            def.availability = BuildingAvailability.Functional;
            def.maxLevel = 35;
            for (int i = 1; i <= 31; i++) def.levels.Add(new BuildingLevelData { level = i });

            Assert.AreEqual(30, HeadquartersProgression.ActiveUpgradeCap(def));
        }

        [Test]
        public void ResolveLevelData_OverlaysV1CostForLevelTwo()
        {
            var def = ScriptableObject.CreateInstance<BuildingDefinition>();
            def.buildingId = "headquarters";
            def.type = BuildingType.Headquarters;
            def.availability = BuildingAvailability.Functional;
            def.levels.Add(new BuildingLevelData { level = 1, upgradeDurationSeconds = 0, powerContribution = 10 });
            def.levels.Add(new BuildingLevelData { level = 2, upgradeDurationSeconds = 30, powerContribution = 100 });

            BuildingLevelData row = HeadquartersProgression.ResolveLevelData(def, 2);
            Assert.NotNull(row);
            Assert.AreEqual(300, row.upgradeDurationSeconds);
            var food = row.upgradeCost.Find(c => c.type == ResourceType.Food);
            Assert.NotNull(food);
            Assert.AreEqual(1200, food.amount);
            Assert.Greater(row.powerContribution, 100);
        }

        [Test]
        public void InstantFinishCostForHeadquartersUsesFiveMinuteBuckets()
        {
            var world = TestWorld.Create();
            try
            {
                world.Upgrades.TryStartUpgrade(TestWorld.Hq);
                ConstructionJobData job = world.Upgrades.GetJob(TestWorld.Hq);
                long remaining = world.Upgrades.RemainingSeconds(job);
                Assert.AreEqual(HeadquartersProgressionConfig.InstantDiamonds(remaining), world.Upgrades.GetInstantFinishCost(TestWorld.Hq));
            }
            finally { world.Cleanup(); }
        }
    }
}