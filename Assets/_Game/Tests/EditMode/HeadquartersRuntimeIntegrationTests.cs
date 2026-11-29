using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>HQ V1 wired into the live services: officer cap, timers, instant upgrade payment, legacy 31-35 saves and the 1-30 path on shipped data.</summary>
    public sealed class HeadquartersRuntimeIntegrationTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp() => world = TestWorld.Create();

        [TearDown]
        public void TearDown()
        {
            world.Cleanup();
            HeadquartersProgression.ResetCacheForTests();
        }

        private BuildingLevelData Hq(int level) => HeadquartersProgression.ResolveLevelData(world.Database.Get(TestWorld.Hq), level);

        [Test]
        public void RuntimeConfig_KeepsTheExactEndpoints()
        {
            HeadquartersProgressionConfig.Level first = HeadquartersProgression.Row(1), last = HeadquartersProgression.Row(30);
            Assert.AreEqual(new long[] { 5, 450, 2000, 90, 1000 }, new long[] { first.officerLevelCap, first.officerAttack, first.officerSp, first.officerDefense, first.headquartersPower });
            Assert.AreEqual(new long[] { 150, 14250, 120000, 2920, 842300 }, new long[] { last.officerLevelCap, last.officerAttack, last.officerSp, last.officerDefense, last.headquartersPower });
        }

        [TestCase(1, 5)]
        [TestCase(2, 10)]
        [TestCase(15, 75)]
        [TestCase(30, 150)]
        [TestCase(33, 150)] // legacy save above the V1 cap
        public void OfficerCap_FollowsTheHeadquartersLevel_InTheHeroService(int hqLevel, int expectedCap)
        {
            var heroes = new HeroManager(world.Data, null, world.Wallet, null) { HeadquartersLevel = () => hqLevel };
            Assert.AreEqual(expectedCap, heroes.LevelCap);
        }

        [Test]
        public void StartUpgrade_UsesV1CostAndTimer_AndPowerFollowsTheV1Row()
        {
            long food = world.Get(ResourceType.Food), wood = world.Get(ResourceType.Wood), steel = world.Get(ResourceType.Steel);
            Assert.AreEqual(UpgradeBlockReason.None, world.Upgrades.TryStartUpgrade(TestWorld.Hq));
            ConstructionJobData job = world.Upgrades.GetJob(TestWorld.Hq);
            Assert.AreEqual(300, job.endUtc - job.startUtc, "HQ 1->2 takes 5 minutes");
            Assert.AreEqual(food - 1200, world.Get(ResourceType.Food));
            Assert.AreEqual(wood - 1000, world.Get(ResourceType.Wood));
            Assert.AreEqual(steel - 650, world.Get(ResourceType.Steel));

            world.Clock.Advance(300);
            Assert.AreEqual(1, world.Upgrades.CompleteFinished());
            Assert.AreEqual(2, world.Buildings.GetLevel(TestWorld.Hq));
            Assert.AreEqual(HeadquartersProgression.Row(2).headquartersPower, PlayerPower.Calculate(world.Data, world.Database).headquarters);
        }

        [Test]
        public void InstantUpgrade_PaysResourcesAndDiamondsOnce_AndRaisesTheLevelNow()
        {
            long food = world.Get(ResourceType.Food), diamonds = world.Get(ResourceType.Diamonds);
            long price = world.Upgrades.GetInstantUpgradeCost(TestWorld.Hq);
            Assert.AreEqual(HeadquartersProgressionConfig.InstantDiamonds(300), price);

            Assert.AreEqual(UpgradeBlockReason.None, world.Upgrades.TryInstantUpgrade(TestWorld.Hq));
            Assert.AreEqual(2, world.Buildings.GetLevel(TestWorld.Hq));
            Assert.AreEqual(0, world.Upgrades.Queue.Count, "the level never waits in the queue");
            Assert.AreEqual(food - 1200, world.Get(ResourceType.Food));
            Assert.AreEqual(diamonds - price, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(1, world.SaveRequests);
        }

        [Test]
        public void InstantUpgrade_WithoutDiamonds_ChargesNothing()
        {
            world.Set(ResourceType.Diamonds, 0);
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(UpgradeBlockReason.NotEnoughDiamonds, world.Upgrades.TryInstantUpgrade(TestWorld.Hq));
            Assert.AreEqual(1, world.Buildings.GetLevel(TestWorld.Hq));
            Assert.AreEqual(food, world.Get(ResourceType.Food));
        }

        [Test]
        public void InstantUpgrade_WithMissingResources_ChargesNoDiamonds()
        {
            world.Set(ResourceType.Food, 100);
            long diamonds = world.Get(ResourceType.Diamonds);
            Assert.AreEqual(UpgradeBlockReason.InsufficientResources, world.Upgrades.TryInstantUpgrade(TestWorld.Hq));
            Assert.AreEqual(diamonds, world.Get(ResourceType.Diamonds));
            Assert.AreEqual(100, world.Get(ResourceType.Food));
            Assert.AreEqual(1, world.Buildings.GetLevel(TestWorld.Hq));
        }

        [Test]
        public void InstantUpgrade_IsNotBlockedByABusyQueue_ButDuplicateUpgradeIs()
        {
            Assert.AreEqual(UpgradeBlockReason.None, world.Upgrades.TryStartUpgrade(TestWorld.Farm));
            Assert.AreEqual(UpgradeBlockReason.None, world.Upgrades.TryInstantUpgrade(TestWorld.Hq));
            Assert.AreEqual(2, world.Buildings.GetLevel(TestWorld.Hq));
            Assert.AreEqual(1, world.Upgrades.Queue.Count);

            Assert.AreEqual(UpgradeBlockReason.QueueFull, world.Upgrades.TryStartUpgrade(TestWorld.Hq), "a timed HQ upgrade still needs a free slot");
            Assert.AreEqual(UpgradeBlockReason.AlreadyUpgrading, world.Upgrades.TryInstantUpgrade(TestWorld.Farm));
        }

        [Test]
        public void InstantUpgrade_NeverSkipsAMissingBuildingRequirement()
        {
            world.SetLevel(TestWorld.Hq, 3); // HQ 4 needs the barracks at level 3 (HeadquartersRules)
            long food = world.Get(ResourceType.Food), diamonds = world.Get(ResourceType.Diamonds);
            Assert.AreEqual(UpgradeBlockReason.RequirementNotMet, world.Upgrades.TryInstantUpgrade(TestWorld.Hq));
            Assert.AreEqual(UpgradeBlockReason.RequirementNotMet, world.Upgrades.TryStartUpgrade(TestWorld.Hq));
            Assert.AreEqual(3, world.Buildings.GetLevel(TestWorld.Hq));
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(diamonds, world.Get(ResourceType.Diamonds));
        }

        [Test]
        public void DoubleTap_OnUpgrade_ChargesOnce()
        {
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(UpgradeBlockReason.None, world.Upgrades.TryStartUpgrade(TestWorld.Hq));
            Assert.AreEqual(UpgradeBlockReason.AlreadyUpgrading, world.Upgrades.TryStartUpgrade(TestWorld.Hq));
            Assert.AreEqual(UpgradeBlockReason.AlreadyUpgrading, world.Upgrades.TryInstantUpgrade(TestWorld.Hq));
            Assert.AreEqual(food - 1200, world.Get(ResourceType.Food));
            Assert.AreEqual(1, world.Upgrades.Queue.Count);
        }

        [Test]
        public void OneDurationRule_ScreenAndScheduleAgree_WithABonus()
        {
            world.Upgrades.DurationMultiplier = () => 0.8; // e.g. a VIP/research bonus
            BuildingLevelData target = world.Upgrades.CheckUpgrade(TestWorld.Hq).target;
            Assert.AreEqual(300, target.upgradeDurationSeconds, "base time from the V1 table");
            Assert.AreEqual(240, world.Upgrades.UpgradeSeconds(target), "bonus applied");
            Assert.AreEqual(world.Upgrades.ScaleSeconds(300), world.Upgrades.UpgradeSeconds(target));
            Assert.AreEqual(UpgradeBlockReason.None, world.Upgrades.TryStartUpgrade(TestWorld.Hq));
            ConstructionJobData job = world.Upgrades.GetJob(TestWorld.Hq);
            Assert.AreEqual(240, job.endUtc - job.startUtc, "the real timer equals what the page shows");
            Assert.AreEqual(HeadquartersProgressionConfig.InstantDiamonds(240), world.Upgrades.GetInstantFinishCost(TestWorld.Hq));
        }

        [Test]
        public void SaveAndReload_DuringHeadquartersConstruction_ContinuesExactly_AndChargesOnce()
        {
            long food = world.Get(ResourceType.Food);
            world.Upgrades.TryStartUpgrade(TestWorld.Hq);
            TestWorld reopened = world.Reload(advanceSeconds: 100);
            try
            {
                Assert.AreEqual(food - 1200, reopened.Get(ResourceType.Food), "nothing charged again on load");
                Assert.AreEqual(0, reopened.Upgrades.CompleteFinished());
                Assert.AreEqual(1, reopened.Buildings.GetLevel(TestWorld.Hq), "no level before completion");
                Assert.AreEqual(200, reopened.Upgrades.RemainingSeconds(reopened.Upgrades.GetJob(TestWorld.Hq)));
                reopened.Clock.Advance(200);
                Assert.AreEqual(1, reopened.Upgrades.CompleteFinished());
                Assert.AreEqual(2, reopened.Buildings.GetLevel(TestWorld.Hq));
                Assert.AreEqual(0, reopened.Upgrades.CompleteFinished(), "completes once");
                Assert.AreEqual(food - 1200, reopened.Get(ResourceType.Food));
            }
            finally { reopened.Cleanup(); }
        }

        [TestCase(1)]
        [TestCase(12)]
        [TestCase(30)]
        public void HeadquartersPower_IsCountedExactlyOnce(int level)
        {
            world.SetLevel(TestWorld.Hq, level);
            PowerBreakdown power = PlayerPower.Calculate(world.Data, world.Database);
            Assert.AreEqual(HeadquartersProgression.Row(level).headquartersPower, power.headquarters);
            long others = 0;
            foreach (BuildingInstanceData b in world.Data.buildings)
                if (b.buildingId != TestWorld.Hq) others += HeadquartersProgression.ResolveLevelData(world.Database.Get(b.buildingId), b.level)?.powerContribution ?? 0;
            Assert.AreEqual(others, power.buildings, "the HQ is not in the building share");
            Assert.AreEqual(power.headquarters + power.buildings + power.research + power.heroes + power.troops, power.Total);
        }

        [Test]
        public void LegacyHeadquarters31To35_KeepTheirLevelAndPower_AndStopUpgrading()
        {
            world.SetLevel(TestWorld.Hq, 33);
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(33, world.Buildings.GetLevel(TestWorld.Hq), "a migration never lowers a level");
            Assert.AreEqual(UpgradeBlockReason.MaxLevel, world.Upgrades.CheckUpgrade(TestWorld.Hq).reason);
            Assert.AreEqual(UpgradeBlockReason.MaxLevel, world.Upgrades.TryInstantUpgrade(TestWorld.Hq));
            Assert.GreaterOrEqual(Hq(33).powerContribution, HeadquartersProgression.Row(30).headquartersPower, "legacy HQ power is never below HQ 30");
            Assert.AreEqual(150, HeadquartersProgression.OfficerLevelCap(33));
        }

        [Test]
        public void FacilityAboveTheHeadquarters_IsKept_AndOnlyWaitsForTheHeadquarters()
        {
            world.SetLevel(TestWorld.Hq, 3);
            world.SetLevel(TestWorld.Farm, 9); // old save: the farm is far above the HQ
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(9, world.Buildings.GetLevel(TestWorld.Farm), "never silently lowered");
            UpgradeCheck farm = world.Upgrades.CheckUpgrade(TestWorld.Farm);
            Assert.AreEqual(UpgradeBlockReason.RequirementNotMet, farm.reason);
            Assert.IsTrue(farm.unmetRequirements.TrueForAll(r => r.buildingId == TestWorld.Hq), "the only thing it waits for is the HQ");
            Assert.AreNotEqual(UpgradeBlockReason.MaxLevel, world.Upgrades.CheckUpgrade(TestWorld.Hq).reason, "the HQ itself can still grow");
        }

        [Test]
        public void LegacyRunningJob_ToLevel31_StillCompletesWithoutLoss()
        {
            world.SetLevel(TestWorld.Hq, 30);
            world.Data.constructionQueue.Add(new ConstructionJobData { jobId = "old", buildingId = TestWorld.Hq, fromLevel = 30, targetLevel = 31, startUtc = TestWorld.StartTime, endUtc = TestWorld.StartTime + 10 });
            world.Clock.Advance(10);
            Assert.AreEqual(1, world.Upgrades.CompleteFinished());
            Assert.AreEqual(31, world.Buildings.GetLevel(TestWorld.Hq));
        }

        /// <summary>No HQ level 2..30 can be locked: every cost fits the storage the player can have at that point, every required building can reach the required level.</summary>
        [Test]
        public void ShippedData_HeadquartersPath1To30_IsNeverLocked()
        {
            BuildingDatabase database = BuildingDatabase.Load();
            var config = ScriptableObject.CreateInstance<GameConfig>();
            try
            {
                BuildingDefinition hq = database.GetHeadquarters();
                BuildingDefinition warehouse = database.definitions.Find(d => d != null && d.type == BuildingType.Warehouse);
                Assert.IsNotNull(hq);
                Assert.IsNotNull(warehouse);
                for (int target = 2; target <= HeadquartersProgressionConfig.MaxLevel; target++)
                {
                    BuildingLevelData row = HeadquartersProgression.ResolveLevelData(hq, target);
                    Assert.IsNotNull(row, "HQ level " + target);
                    // With HQ at target-1 the warehouse may be one level higher (HQ requirement = level - 1).
                    int warehouseLevel = Mathf.Min(warehouse.maxLevel, target);
                    long bonus = warehouse.GetLevel(warehouseLevel)?.storageCapacity ?? 0;
                    foreach (ResourceAmount cost in row.upgradeCost)
                    {
                        bool bulk = cost.type == ResourceType.Food || cost.type == ResourceType.Wood || cost.type == ResourceType.Steel || cost.type == ResourceType.Fuel;
                        long capacity = config.GetCapacity(cost.type) + (bulk ? bonus : 0);
                        Assert.LessOrEqual(cost.amount, capacity, $"HQ {target} {cost.type} exceeds storage");
                    }
                    foreach (BuildingRequirement requirement in HeadquartersRules.For(database, target))
                    {
                        BuildingDefinition needed = database.Get(requirement.buildingId);
                        Assert.IsTrue(needed.IsFunctional, requirement.buildingId);
                        Assert.LessOrEqual(requirement.level, needed.maxLevel, $"HQ {target} needs {requirement.buildingId} {requirement.level}");
                        Assert.LessOrEqual(requirement.level, target, "a requirement can be built while HQ is target - 1");
                    }
                }
            }
            finally { Object.DestroyImmediate(config); }
        }
    }
}
