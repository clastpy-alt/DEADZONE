using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.SaveSystem;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 05.5.4 / 02.08 upgrade paths on the shipped building data: every building can reach its top level (no prerequisite deadlock), the headquarters path 1 to
    /// the maximum exists, and no upgrade costs more of a bulk material than storage can ever hold. Pure data checks on the shipped database; not a time or fun measurement.
    /// </summary>
    public sealed class UpgradePathTests
    {
        private static readonly ResourceType[] BulkMaterials = { ResourceType.Food, ResourceType.Wood, ResourceType.Steel, ResourceType.Fuel };

        private BuildingDatabase database;
        private GameConfig config;

        [SetUp]
        public void SetUp()
        {
            database = BuildingDatabase.Load();
            config = GameConfig.Load();
        }

        private static long Of(IEnumerable<ResourceAmount> lines, ResourceType type) => lines.Where(l => l.type == type).Sum(l => l.amount);

        private IEnumerable<BuildingDefinition> Definitions => database.definitions.Where(d => d != null);

        /// <summary>Levels each building can reach if resources and time were no limit, only the requirements between buildings: the order does not matter, a fixed point does.</summary>
        private Dictionary<string, int> ReachableLevels()
        {
            var level = Definitions.ToDictionary(d => d.buildingId, d => 1);
            string hqId = database.GetHeadquarters().buildingId;
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (BuildingDefinition def in Definitions)
                {
                    int next = level[def.buildingId] + 1;
                    if (next > def.maxLevel) continue;
                    if (level[hqId] < def.unlockHeadquartersLevel) continue;          // the building is not available yet
                    BuildingLevelData data = def.GetLevel(next);
                    if (data == null) continue;
                    bool met = data.requirements == null || data.requirements.All(r => level.TryGetValue(r.buildingId, out int have) && have >= r.level);
                    if (!met) continue;
                    level[def.buildingId] = next;
                    changed = true;
                }
            }
            return level;
        }

        [Test]
        public void EveryBuilding_CanReachItsTopLevel_ThroughItsRequirements()
        {
            Dictionary<string, int> reached = ReachableLevels();
            foreach (BuildingDefinition def in Definitions)
                Assert.AreEqual(def.maxLevel, reached[def.buildingId], $"{def.buildingId} gets stuck at level {reached[def.buildingId]}: a requirement can never be met");
        }

        [Test]
        public void EveryRequirement_PointsAtABuildingAndALevelThatExist()
        {
            var ids = Definitions.ToDictionary(d => d.buildingId, d => d.maxLevel);
            foreach (BuildingDefinition def in Definitions)
                for (int level = 1; level <= def.maxLevel; level++)
                {
                    BuildingLevelData data = def.GetLevel(level);
                    if (data?.requirements == null) continue;
                    foreach (BuildingRequirement r in data.requirements)
                    {
                        Assert.IsTrue(ids.ContainsKey(r.buildingId), $"{def.buildingId} level {level} needs the unknown building '{r.buildingId}'");
                        Assert.LessOrEqual(r.level, ids[r.buildingId], $"{def.buildingId} level {level} needs {r.buildingId} level {r.level}, above its maximum");
                        Assert.AreNotEqual(def.buildingId, r.buildingId, $"{def.buildingId} level {level} requires itself");
                    }
                }
        }

        [Test]
        public void TheHeadquartersPath_ExistsFromLevelOneToTheTop_AndEachStepNeedsNothingTheOthersCannotGive()
        {
            BuildingDefinition hq = Definitions.Single(d => d.type == BuildingType.Headquarters);
            Dictionary<string, int> reached = ReachableLevels();
            Assert.AreEqual(hq.maxLevel, reached[hq.buildingId], "the headquarters reaches its top level");
            Assert.GreaterOrEqual(hq.maxLevel, 35);

            // Whatever a headquarters step asks of other buildings must itself be buildable at a lower headquarters level, or the path would be circular.
            for (int level = 2; level <= hq.maxLevel; level++)
                foreach (BuildingRequirement r in hq.GetLevel(level).requirements ?? new List<BuildingRequirement>())
                {
                    BuildingDefinition other = Definitions.Single(d => d.buildingId == r.buildingId);
                    if (other == hq) continue;
                    for (int needed = 2; needed <= r.level; needed++)
                        foreach (BuildingRequirement dep in other.GetLevel(needed).requirements ?? new List<BuildingRequirement>())
                            if (dep.buildingId == hq.buildingId)
                                Assert.Less(dep.level, level, $"headquarters level {level} needs {other.buildingId} {needed}, which in turn needs headquarters level {dep.level}");
                }
        }

        [Test]
        public void NoUpgrade_CostsMoreOfABulkMaterial_ThanStorageCanEverHold()
        {
            BuildingDefinition warehouse = Definitions.Single(d => d.type == BuildingType.Warehouse);
            long bonus = warehouse.GetLevel(warehouse.maxLevel).storageCapacity;
            var worst = new Dictionary<ResourceType, (long amount, string where)>();
            foreach (BuildingDefinition def in Definitions)
                for (int level = 2; level <= def.maxLevel; level++)
                    foreach (ResourceAmount cost in def.GetLevel(level).upgradeCost ?? new List<ResourceAmount>())
                    {
                        if (!BulkMaterials.Contains(cost.type)) continue;
                        if (!worst.TryGetValue(cost.type, out var best) || cost.amount > best.amount) worst[cost.type] = (cost.amount, $"{def.buildingId} {level}");
                        long ceiling = config.GetCapacity(cost.type) + bonus;
                        Assert.LessOrEqual(cost.amount, ceiling, $"{def.buildingId} level {level} costs {cost.amount} {cost.type}; storage holds at most {ceiling} even with a top warehouse");
                    }
            TestContext.WriteLine("most expensive upgrade per bulk material: " + string.Join("; ", worst.Select(kv => $"{kv.Key} {kv.Value.amount} ({kv.Value.where}) of {config.GetCapacity(kv.Key) + bonus}")));
        }

        [Test]
        public void TheWarehouseItself_CanAlwaysBeUpgraded_WithTheStorageItAlreadyGives()
        {
            BuildingDefinition warehouse = Definitions.Single(d => d.type == BuildingType.Warehouse);
            for (int level = 2; level <= warehouse.maxLevel; level++)
            {
                long capacityBefore = warehouse.GetLevel(level - 1).storageCapacity;
                foreach (ResourceAmount cost in warehouse.GetLevel(level).upgradeCost ?? new List<ResourceAmount>())
                {
                    if (!BulkMaterials.Contains(cost.type)) continue;
                    Assert.LessOrEqual(cost.amount, config.GetCapacity(cost.type) + capacityBefore,
                        $"warehouse level {level} costs {cost.amount} {cost.type} but level {level - 1} only holds {config.GetCapacity(cost.type) + capacityBefore}: the warehouse could never be upgraded");
                }
            }
        }

        [Test]
        public void StorageGrowsWithEveryWarehouseLevel_AndUpgradeTimesNeverFallAsALevelRises()
        {
            BuildingDefinition warehouse = Definitions.Single(d => d.type == BuildingType.Warehouse);
            for (int level = 2; level <= warehouse.maxLevel; level++)
                Assert.Greater(warehouse.GetLevel(level).storageCapacity, warehouse.GetLevel(level - 1).storageCapacity, $"warehouse level {level} stores more than level {level - 1}");
            foreach (BuildingDefinition def in Definitions)
                for (int level = 3; level <= def.maxLevel; level++)
                    Assert.GreaterOrEqual(def.GetLevel(level).upgradeDurationSeconds, def.GetLevel(level - 1).upgradeDurationSeconds, $"{def.buildingId} level {level} builds faster than level {level - 1}");
        }

        [Test]
        public void PrintHeadquartersPace()
        {
            BuildingDefinition hq = Definitions.Single(d => d.type == BuildingType.Headquarters);
            var sb = new System.Text.StringBuilder("HEADQUARTERS UPGRADE TIME (each level and the running total in days of building time, queue of 1)");
            sb.AppendLine();
            double total = 0;
            for (int level = 2; level <= hq.maxLevel; level++)
            {
                double days = hq.GetLevel(level).upgradeDurationSeconds / 86400.0;
                total += days;
                if (level <= 6 || level % 5 == 0 || level >= 33) sb.AppendLine($"level {level,2}: {days,7:0.0} days   total {total,8:0.0} days");
            }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }
    }
}
