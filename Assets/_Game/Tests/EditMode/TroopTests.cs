using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class TroopTests
    {
        private TestWorld world;
        private TroopService troops;
        private int changes;

        [SetUp]
        public void SetUp()
        {
            world = TestWorld.Create();
            world.Set(ResourceType.Food, 100_000);
            world.Set(ResourceType.Steel, 100_000);
            world.Set(ResourceType.Fuel, 100_000);
            troops = Build(world);
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        private TroopService Build(TestWorld w) => new TroopService(w.Data, w.Wallet, w.Clock, LevelOf(w), 80, 1, () => changes++);

        private static System.Func<BuildingType, int> LevelOf(TestWorld w) => type =>
        {
            int best = 0;
            foreach (BuildingInstanceData instance in w.Buildings.Instances)
            {
                BuildingDefinition definition = w.Buildings.GetDefinition(instance.buildingId);
                if (definition != null && definition.type == type) best = Mathf.Max(best, instance.level);
            }
            return best;
        };

        [Test]
        public void Catalog_HasSixteenUnitsTenTiersWithUniqueIdsAndOnlyT1ToT3Active()
        {
            Assert.AreEqual(160, TroopCatalog.All.Count);
            Assert.AreEqual(160, TroopCatalog.All.Select(t => t.troopId).Distinct().Count());
            Assert.AreEqual(16, TroopCatalog.All.Select(t => t.unitId).Distinct().Count());
            Assert.IsTrue(TroopCatalog.All.All(t => t.active), "every tier exists as data");
            Assert.IsTrue(TroopCatalog.All.All(t => t.requiredBuildingLevel >= 1 && t.requiredHeadquarters >= 1));
            Assert.IsTrue(TroopCatalog.All.Where(t => t.tier < 10).All(t => string.IsNullOrEmpty(t.requiredResearchId)));
            Assert.IsTrue(TroopCatalog.All.Where(t => t.tier == 10).All(t => t.requiredHeadquarters >= 30 && t.requiredResearchId == TroopCatalog.EliteResearchId));
            Assert.IsTrue(TroopCatalog.All.All(t => t.attack > 0 && t.defense > 0 && t.health > 0 && t.trainSeconds > 0 && t.carryCapacity > 0
                && t.moveSpeed > 0 && t.combatPower > 0 && t.cost.Count > 0 && t.cost.All(c => c.amount > 0)));
        }

        [Test]
        public void Catalog_StatsGrowWithEveryTier()
        {
            foreach (TroopDefinition definition in TroopCatalog.All.Where(t => t.tier < TroopDefinition.MaxTier))
            {
                TroopDefinition next = TroopCatalog.Next(definition);
                Assert.Greater(next.attack, definition.attack, definition.troopId);
                Assert.Greater(next.combatPower, definition.combatPower, definition.troopId);
                Assert.Greater(next.trainSeconds, definition.trainSeconds, definition.troopId);
            }
        }

        [Test]
        public void Train_ChargesCostAndDeliversAfterTheTrainingTime()
        {
            TroopDefinition recruit = TroopCatalog.Get("recruit_t1");
            long foodBefore = world.Get(ResourceType.Food);

            Assert.AreEqual(TrainBlockReason.None, troops.Train("recruit_t1", 5));
            Assert.AreEqual(foodBefore - recruit.cost.First(c => c.type == ResourceType.Food).amount * 5, world.Get(ResourceType.Food));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));

            world.Clock.Advance(recruit.trainSeconds * 5 - 1);
            Assert.AreEqual(0, troops.CompleteFinished());
            world.Clock.Advance(1);
            Assert.AreEqual(1, troops.CompleteFinished());
            Assert.AreEqual(5, troops.GetCount("recruit_t1"));
            Assert.AreEqual(0, troops.CompleteFinished(), "a batch is delivered only once");
            Assert.AreEqual(5, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Train_RejectsInvalidRequestsWithoutChargingAnything()
        {
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(TrainBlockReason.UnknownTroop, troops.Train("nope", 1));
            Assert.AreEqual(TrainBlockReason.InvalidQuantity, troops.Train("recruit_t1", 0));
            Assert.AreEqual(TrainBlockReason.InvalidQuantity, troops.Train("recruit_t1", -3));
            Assert.AreEqual(TrainBlockReason.BuildingLevelTooLow, troops.Train("recruit_t4", 1));
            Assert.AreEqual(TrainBlockReason.BuildingLevelTooLow, troops.Train("recruit_t2", 1));
            Assert.AreEqual(TrainBlockReason.BuildingMissing, troops.Train("light_tank_t1", 1));
            Assert.AreEqual(TrainBlockReason.QuantityTooHigh, troops.Train("recruit_t1", TroopService.BatchLimit(1) + 1));
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(0, troops.Queue.Count);
        }

        [Test]
        public void Train_NeedsEnoughResourcesAndOneBatchPerBuilding()
        {
            world.Set(ResourceType.Food, 10);
            long steel = world.Get(ResourceType.Steel);
            Assert.AreEqual(TrainBlockReason.CannotAfford, troops.Train("recruit_t1", 1));
            Assert.AreEqual(steel, world.Get(ResourceType.Steel), "a failed payment changes nothing");

            world.Set(ResourceType.Food, 10_000);
            Assert.AreEqual(TrainBlockReason.None, troops.Train("recruit_t1", 1));
            Assert.AreEqual(TrainBlockReason.QueueBusy, troops.Train("assault_infantry_t1", 1));
            Assert.AreEqual(1, troops.Queue.Count);
        }

        [Test]
        public void HigherBarracksLevelUnlocksTierAndBatchSize()
        {
            world.SetLevel(TestWorld.Barracks, 5);
            Assert.AreEqual(TrainBlockReason.HeadquartersTooLow, troops.CanTrain("recruit_t2", 1), "T2 also needs Headquarters 3");
            world.SetLevel(TestWorld.Hq, 3);
            Assert.AreEqual(TrainBlockReason.None, troops.CanTrain("recruit_t2", TroopService.BatchLimit(5)));
            Assert.AreEqual(TrainBlockReason.BuildingLevelTooLow, troops.CanTrain("recruit_t3", 1));
        }

        [Test]
        public void Cancel_RefundsConfiguredShareOnlyOnce()
        {
            long food = world.Get(ResourceType.Food);
            troops.Train("recruit_t1", 10);
            string jobId = troops.Queue[0].jobId;
            long paid = food - world.Get(ResourceType.Food);

            Assert.IsTrue(troops.Cancel(jobId));
            Assert.IsFalse(troops.Cancel(jobId));
            Assert.AreEqual(food - paid + paid * 80 / 100, world.Get(ResourceType.Food));
            Assert.AreEqual(0, troops.Queue.Count);
        }

        [Test]
        public void InstantFinish_PaysDiamondsAndNeverWithoutThem()
        {
            troops.Train("recruit_t1", 10);
            string jobId = troops.Queue[0].jobId;
            long cost = troops.GetInstantFinishCost(jobId);
            Assert.Greater(cost, 0);

            world.Set(ResourceType.Diamonds, cost - 1);
            Assert.IsFalse(troops.TryInstantFinish(jobId));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));

            world.Set(ResourceType.Diamonds, cost);
            Assert.IsTrue(troops.TryInstantFinish(jobId));
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.AreEqual(0, world.Get(ResourceType.Diamonds));
            Assert.IsFalse(troops.TryInstantFinish(jobId));
        }

        [Test]
        public void Speedup_ShortensAndCompletesTheBatch()
        {
            troops.Train("recruit_t1", 10);
            string jobId = troops.Queue[0].jobId;
            Assert.IsTrue(troops.ApplySpeedup(jobId, 30));
            Assert.AreEqual(70, troops.RemainingSeconds(troops.Queue[0]));
            Assert.IsTrue(troops.ApplySpeedup(jobId, 1000));
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.IsFalse(troops.ApplySpeedup(jobId, 5));
        }

        [Test]
        public void OfflineTraining_IsDeliveredExactlyOnceAfterReload()
        {
            troops.Train("recruit_t1", 10);
            TestWorld reloaded = world.Reload(10_000);
            TroopService reloadedTroops = Build(reloaded);

            Assert.AreEqual(1, reloadedTroops.CompleteFinished());
            Assert.AreEqual(10, reloadedTroops.GetCount("recruit_t1"));

            TroopService again = Build(reloaded.Reload(10_000));
            Assert.AreEqual(0, again.CompleteFinished());
            Assert.AreEqual(10, again.GetCount("recruit_t1"));
        }

        [Test]
        public void Promote_ConsumesLowerTierAndChargesHalfOfNextTier()
        {
            world.SetLevel(TestWorld.Barracks, 5);
            world.SetLevel(TestWorld.Hq, 3);
            troops.AddTroops("recruit_t1", 10);
            TroopDefinition next = TroopCatalog.Get("recruit_t2");
            long food = world.Get(ResourceType.Food);

            Assert.AreEqual(TrainBlockReason.None, troops.Promote("recruit_t1", 4));
            Assert.AreEqual(6, troops.GetCount("recruit_t1"));
            Assert.AreEqual(4, troops.GetCount("recruit_t2"));
            Assert.AreEqual(food - next.cost.First(c => c.type == ResourceType.Food).amount * 4 / 2, world.Get(ResourceType.Food));

            Assert.AreEqual(TrainBlockReason.InvalidQuantity, troops.Promote("recruit_t1", 7));
            troops.AddTroops("recruit_t3", 1);
            Assert.AreEqual(TrainBlockReason.BuildingLevelTooLow, troops.Promote("recruit_t3", 1));
            Assert.AreEqual(6, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Promote_RespectsBuildingLevel()
        {
            troops.AddTroops("recruit_t1", 3);
            Assert.AreEqual(TrainBlockReason.BuildingLevelTooLow, troops.Promote("recruit_t1", 1));
            Assert.AreEqual(3, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Power_SumsTroopsAndIsATroopCategorySource()
        {
            Assert.AreEqual(PowerCategory.Troop, troops.Category);
            Assert.AreEqual(0, troops.GetPower());
            troops.AddTroops("recruit_t1", 10);
            troops.AddTroops("heavy_infantry_t1", 2);
            Assert.AreEqual(TroopCatalog.Get("recruit_t1").combatPower * 10 + TroopCatalog.Get("heavy_infantry_t1").combatPower * 2, troops.GetPower());
        }

        [Test]
        public void AddTroops_NeverGoesNegativeAndIgnoresUnknownIds()
        {
            Assert.AreEqual(0, troops.AddTroops("nope", 5));
            Assert.AreEqual(0, troops.AddTroops("recruit_t1", -5));
            troops.AddTroops("recruit_t1", 3);
            Assert.AreEqual(-3, troops.AddTroops("recruit_t1", -10));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Save_RoundTripKeepsTroopsAndTrainingQueue()
        {
            troops.AddTroops("recruit_t1", 7);
            troops.Train("assault_infantry_t1", 3);
            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.AreEqual(7, copy.troops.Find(t => t.troopId == "recruit_t1").count);
            Assert.AreEqual(1, copy.trainingQueue.Count);
            Assert.AreEqual(3, copy.trainingQueue[0].quantity);
            Assert.Greater(copy.trainingQueue[0].paid.Count, 0);
        }

        [Test]
        public void Migration_V6ToV7_KeepsEverythingAndStartsWithNoTroops()
        {
            PlayerData data = world.Data;
            data.troops = null;
            data.trainingQueue = null;
            long food = world.Get(ResourceType.Food);

            SaveMigration.Migrate(data, 6, TestWorld.StartTime);

            Assert.IsNotNull(data.troops);
            Assert.IsNotNull(data.trainingQueue);
            Assert.AreEqual(0, data.troops.Count);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(11, SaveService.CurrentVersion);
        }

        [Test]
        public void Sanitize_DropsBrokenTroopEntries()
        {
            world.Data.troops = new List<TroopStackData>
            {
                new TroopStackData { troopId = "recruit_t1", count = 5 },
                new TroopStackData { troopId = "recruit_t1", count = 9 },
                new TroopStackData { troopId = "ghost", count = 5 },
                new TroopStackData { troopId = "recruit_t2", count = -4 }
            };
            world.Data.trainingQueue = new List<TrainingJobData>
            {
                new TrainingJobData { troopId = "recruit_t1", quantity = 0 },
                new TrainingJobData { troopId = "recruit_t1", quantity = 2, endUtc = 5 },
                new TrainingJobData { troopId = "assault_infantry_t1", quantity = 2, endUtc = 5 }
            };

            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(1, world.Data.troops.Count);
            Assert.AreEqual(5, world.Data.troops[0].count);
            Assert.AreEqual(1, world.Data.trainingQueue.Count, "one batch per training building");
            Assert.IsFalse(string.IsNullOrEmpty(world.Data.trainingQueue[0].jobId));
        }
    }
}
