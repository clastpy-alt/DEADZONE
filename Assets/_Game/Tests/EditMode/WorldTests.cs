using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 05: world map, army marches, resource gathering, radar missions, research and save compatibility.</summary>
    public sealed class WorldTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private TroopService troops;
        private SquadService squad;
        private HospitalService hospital;
        private BattleService battles;
        private ResearchService research;
        private MarchService marches;
        private RadarService radar;
        private int radarLevel;
        private int labLevel;
        private int maxMarches = 2;
        private readonly List<Object> created = new List<Object>();

        private static System.Func<BuildingType, int> LevelOf(TestWorld w) => type =>
        {
            int best = 0;
            foreach (BuildingInstanceData instance in w.Buildings.Instances)
            {
                BuildingDefinition d = w.Buildings.GetDefinition(instance.buildingId);
                if (d != null && d.type == type) best = Mathf.Max(best, instance.level);
            }
            return best;
        };

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy, ResourceType.Wood })
                world.Set(t, 100_000);
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = "marcus"; hero.nameKey = "hero.marcus"; hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
            created.Add(hero);
            heroDb.definitions.Add(hero);
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            radarLevel = 0;
            labLevel = 0;
            maxMarches = 2;
            Wire();
        }

        private void Wire()
        {
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
            hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, LevelOf(world), () => { });
            research = new ResearchService(world.Data, world.Wallet, world.Clock, () => labLevel, 80, 1, () => { });
            squad.Research = research.Multiplier;
            marches = new MarchService(world.Data, troops, hospital, world.Wallet, world.Clock, () => maxMarches, research.Multiplier, () => { });
            radar = new RadarService(world.Data, battles, world.Wallet, world.Clock, () => radarLevel, research.Multiplier, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private static WorldNode NearestVisible(System.Func<WorldNode, bool> filter, int skip = 0) =>
            WorldMap.Nodes.Where(n => n.kind != WorldNodeKind.PlayerBase && WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius) && filter(n))
                .OrderBy(n => WorldMap.Distance(n.x, n.y)).Skip(skip).First();

        private List<TroopStackData> Army(string troopId, long count)
        {
            troops.AddTroops(troopId, count);
            return new List<TroopStackData> { new TroopStackData { troopId = troopId, count = count } };
        }

        // ---------------------------------------------------------------- map

        [Test]
        public void Map_IsDeterministicUniqueAndHasEveryKindOfPlace()
        {
            Assert.AreEqual(100, WorldMap.Nodes.Count);
            Assert.AreEqual(WorldMap.Nodes.Count, WorldMap.Nodes.Select(n => n.id).Distinct().Count());
            Assert.AreEqual(WorldMap.Nodes.Count, WorldMap.Nodes.Select(n => n.y * WorldMap.Size + n.x).Distinct().Count());
            Assert.IsTrue(WorldMap.Nodes.All(n => WorldMap.InBounds(n.x, n.y)));
            Assert.AreEqual("base", WorldMap.At(WorldMap.BaseX, WorldMap.BaseY).id);
            Assert.IsTrue(WorldMap.Nodes.Where(n => n.IsGatherable).All(n => n.capacity > 0));
            foreach (WorldNodeKind kind in System.Enum.GetValues(typeof(WorldNodeKind)))
                Assert.IsNotEmpty(WorldMap.Search(kind), kind.ToString());
        }

        [Test]
        public void Map_FogSearchAndCoordinatesWork()
        {
            List<WorldNode> all = WorldMap.Search(WorldNodeKind.Forest);
            Assert.AreEqual(all.OrderBy(n => WorldMap.Distance(n.x, n.y)).Select(n => n.id), all.Select(n => n.id));
            Assert.IsTrue(WorldMap.Search(WorldNodeKind.Forest, 6).All(n => WorldMap.Distance(n.x, n.y) <= 6));
            Assert.IsTrue(WorldMap.IsVisible(WorldMap.BaseX, WorldMap.BaseY, 0));
            Assert.IsFalse(WorldMap.IsVisible(0, 0, WorldMap.StartRadius));
            Assert.AreEqual("16:16", WorldMap.Coordinates(WorldMap.Get("base")));
        }

        [Test]
        public void Map_DefendersAndLootGrowWithLevel()
        {
            WorldNode low = new WorldNode { id = "t1", kind = WorldNodeKind.ZombieHorde, level = 1 };
            WorldNode high = new WorldNode { id = "t2", kind = WorldNodeKind.ZombieHorde, level = 8 };
            Assert.Greater(WorldMap.Defenders(high).Sum(p => p.Value), WorldMap.Defenders(low).Sum(p => p.Value));
            WorldNode city1 = new WorldNode { kind = WorldNodeKind.AbandonedCity, level = 1 };
            WorldNode city5 = new WorldNode { kind = WorldNodeKind.AbandonedCity, level = 5 };
            Assert.Greater(WorldMap.Loot(city5)[0].Value, WorldMap.Loot(city1)[0].Value);
            Assert.IsTrue(WorldMap.Defenders(new WorldNode { kind = WorldNodeKind.MutantBoss, level = 4 }).Any(p => p.Key == ZombieKind.AlphaMutant));
        }

        // ---------------------------------------------------------------- research

        [Test]
        public void Research_NeedsLabLevelPrerequisiteAndResources()
        {
            Assert.AreEqual(ResearchBlockReason.UnknownTech, research.Start("ghost"));
            Assert.AreEqual(ResearchBlockReason.LabMissing, research.Start("weapons"));
            labLevel = 1;
            Assert.AreEqual(ResearchBlockReason.PrerequisiteMissing, research.Start("tactics"));
            world.Set(ResourceType.Gold, 10);
            long steel = world.Get(ResourceType.Steel);
            Assert.AreEqual(ResearchBlockReason.CannotAfford, research.Start("weapons"));
            Assert.AreEqual(steel, world.Get(ResourceType.Steel), "nothing is charged when it cannot be afforded");
        }

        [Test]
        public void Research_CompletesOnceChargesOnceAndGivesBonusAndPower()
        {
            labLevel = 1;
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(ResearchBlockReason.None, research.Start("weapons"));
            Assert.AreEqual(gold - ResearchCatalog.Cost(1).First(c => c.type == ResourceType.Gold).amount, world.Get(ResourceType.Gold));
            Assert.AreEqual(ResearchBlockReason.PrerequisiteMissing, research.Start("armor"), "the queue still validates prerequisites");
            Assert.AreEqual(ResearchBlockReason.None, research.Start("gathering"), "a free technology joins the queue");
            Assert.AreEqual(1, research.Queue.Count);
            Assert.AreEqual(ResearchBlockReason.Busy, research.Start("packs"), "the queue is full");

            Assert.IsFalse(research.CompleteFinished());
            world.Clock.Advance(ResearchCatalog.Seconds(1));
            Assert.IsTrue(research.CompleteFinished());
            Assert.IsFalse(research.CompleteFinished());
            Assert.AreEqual(1, research.GetLevel("weapons"));
            Assert.AreEqual(1.05, research.Multiplier(ResearchEffect.TroopAttack), 1e-9);
            Assert.AreEqual(ResearchPower.PowerForLevel(1), research.GetPower(), "technology power follows the spec curve");
            Assert.AreEqual(ResearchBlockReason.LabLevelTooLow, research.Start("weapons"), "level 2 needs lab level 3");
        }

        [Test]
        public void Research_CancelRefundsAndInstantFinishNeedsDiamonds()
        {
            labLevel = 1;
            research.Start("weapons");
            long goldAfter = world.Get(ResourceType.Gold);
            Assert.IsTrue(research.Cancel());
            Assert.IsFalse(research.Cancel());
            Assert.Greater(world.Get(ResourceType.Gold), goldAfter);

            research.Start("weapons");
            world.Set(ResourceType.Gold, 0);
            Assert.IsFalse(research.TryInstantFinish());
            Assert.AreEqual(0, research.GetLevel("weapons"));
            world.Set(ResourceType.Gold, 100);
            Assert.IsTrue(research.TryInstantFinish());
            Assert.AreEqual(1, research.GetLevel("weapons"));
        }

        [Test]
        public void Research_OfflineCompletionAfterReload()
        {
            labLevel = 1;
            research.Start("packs");
            world = world.Reload(100_000);
            Wire();
            Assert.IsTrue(research.CompleteFinished());
            Assert.AreEqual(1, research.GetLevel("packs"));
            Assert.IsFalse(research.CompleteFinished());
        }

        [Test]
        public void Research_CatalogIsConsistent()
        {
            Assert.AreEqual(ResearchCatalog.TargetTechnologies, ResearchCatalog.Definitions.Count);
            Assert.AreEqual(ResearchCatalog.TargetTechnologies, ResearchCatalog.Definitions.Select(d => d.techId).Distinct().Count());
            Assert.AreEqual(11, ResearchCatalog.Definitions.Select(d => d.category).Distinct().Count()); // 10 legacy + Seasonal
            foreach (ResearchDefinition d in ResearchCatalog.Definitions.Where(d => d.prerequisiteId != null))
                Assert.IsNotNull(ResearchCatalog.Get(d.prerequisiteId), d.techId);
            Assert.Greater(ResearchCatalog.Cost(3)[0].amount, ResearchCatalog.Cost(2)[0].amount);
            Assert.Greater(ResearchCatalog.Seconds(3), ResearchCatalog.Seconds(2));
        }

        // ---------------------------------------------------------------- marches: gathering

        [Test]
        public void Gather_TakesTroopsAwayAndPaysOnlyWhenTheyAreHome()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            List<TroopStackData> army = Army("recruit_t1", 30);
            long before = world.Get(node.resource);

            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, army, out MarchData march));
            Assert.AreEqual(0, troops.GetCount("recruit_t1"), "troops are away");

            world.Clock.Advance(march.arriveUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(MarchPhase.Working, marches.Marches[0].phase);
            long carried = marches.Marches[0].gatherAmount;
            Assert.AreEqual(System.Math.Min(30 * TroopCatalog.Get("recruit_t1").carryCapacity, node.capacity), carried);
            Assert.AreEqual(node.capacity - carried, marches.GetRemaining(node));
            Assert.AreEqual(before, world.Get(node.resource), "nothing is paid while gathering");

            world.Clock.Advance(marches.Marches[0].workEndUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(MarchPhase.Returning, marches.Marches[0].phase);
            Assert.AreEqual(before, world.Get(node.resource), "nothing is paid while returning");

            world.Clock.Advance(marches.Marches[0].returnUtc - world.Clock.Now);
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(before + carried, world.Get(node.resource));
            Assert.AreEqual(30, troops.GetCount("recruit_t1"));
            Assert.AreEqual(WorldMap.StartRadius + 1, marches.ExploredRadius);
        }

        [Test]
        public void Gather_OfflineSettlesAllPhasesExactlyOnce()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            marches.Dispatch(node.id, Army("recruit_t1", 10), out _);
            long before = world.Get(node.resource);

            world = world.Reload(1_000_000);
            Wire();
            Assert.AreEqual(1, marches.Marches.Count);
            marches.Process();
            long after = world.Get(node.resource);
            Assert.Greater(after, before);
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            marches.Process();
            Assert.AreEqual(after, world.Get(node.resource), "no second payout");
        }

        [Test]
        public void Dispatch_Validations_ChangeNothingWhenRejected()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            WorldNode other = NearestVisible(n => n.IsGatherable, 1);
            WorldNode far = WorldMap.Nodes.First(n => !WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius));
            List<TroopStackData> army = Army("recruit_t1", 10);

            Assert.AreEqual(MarchBlockReason.UnknownNode, marches.Dispatch("ghost", army, out _));
            Assert.AreEqual(MarchBlockReason.UnknownNode, marches.Dispatch("base", army, out _));
            Assert.AreEqual(MarchBlockReason.NotVisible, marches.Dispatch(far.id, army, out _));
            Assert.AreEqual(MarchBlockReason.NoTroops, marches.Dispatch(node.id, new List<TroopStackData>(), out _));
            Assert.AreEqual(MarchBlockReason.NotEnoughTroops, marches.Dispatch(node.id, new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 11 } }, out _));
            Assert.AreEqual(MarchBlockReason.UnknownTroop, marches.Dispatch(node.id, new List<TroopStackData> { new TroopStackData { troopId = "ghost", count = 1 } }, out _));
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));

            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 5 } }, out _));
            Assert.AreEqual(MarchBlockReason.AlreadyTargeted, marches.Dispatch(node.id, new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 5 } }, out _));
            maxMarches = 1;
            Assert.AreEqual(MarchBlockReason.TooManyMarches, marches.Dispatch(other.id, new List<TroopStackData> { new TroopStackData { troopId = "recruit_t1", count = 5 } }, out _));
            Assert.AreEqual(5, troops.GetCount("recruit_t1"));
        }

        [Test]
        public void Recall_BringsAnOutboundArmyHomeWithoutRewards()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            long before = world.Get(node.resource);
            marches.Dispatch(node.id, Army("recruit_t1", 10), out MarchData march);
            world.Clock.Advance(2);
            Assert.IsTrue(marches.Recall(march.marchId));
            Assert.IsFalse(marches.Recall(march.marchId));
            world.Clock.Advance(1000);
            marches.Process();
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.AreEqual(before, world.Get(node.resource));
            Assert.AreEqual(node.capacity, marches.GetRemaining(node), "the node was never touched");
        }

        [Test]
        public void ResearchSpeedsUpMarchesAndCarry()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            List<TroopStackData> army = Army("recruit_t1", 10);
            long baseCarry = marches.CarryCapacity(army);
            long baseTravel = marches.TravelSeconds(node, army);

            world.Data.world.research.Add(new ResearchLevelData { techId = "packs", level = 5 });
            world.Data.world.research.Add(new ResearchLevelData { techId = "engines", level = 5 });
            Assert.Greater(marches.CarryCapacity(army), baseCarry);
            Assert.Less(marches.TravelSeconds(node, army), baseTravel);
        }

        // ---------------------------------------------------------------- marches: fighting

        [Test]
        public void Fight_VictoryPaysLootAtHomeAndSurvivorsReturn()
        {
            WorldNode node = WorldMap.Nodes.Where(n => n.IsFightable && n.kind != WorldNodeKind.MutantBoss && WorldMap.IsVisible(n.x, n.y, WorldMap.StartRadius))
                .OrderBy(n => n.level).First();
            List<TroopStackData> army = Army("heavy_infantry_t1", 300);
            ResourceType lootType = WorldMap.Loot(node)[0].Key;
            long before = world.Get(lootType);

            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(node.id, army, out MarchData march));
            world.Clock.Advance(march.arriveUtc - world.Clock.Now);
            marches.Process();

            MarchData m = marches.Marches[0];
            Assert.IsTrue(m.fought);
            Assert.IsTrue(m.victory);
            Assert.AreEqual(MarchPhase.Returning, m.phase);
            Assert.AreEqual(before, world.Get(lootType), "loot is paid only at home");
            Assert.AreEqual(1, world.Data.battleReports.Count);
            Assert.IsTrue(marches.IsCleared(node));

            long survivors = m.troops.Sum(s => s.count);
            world.Clock.Advance(m.returnUtc - world.Clock.Now);
            marches.Process();
            Assert.Greater(world.Get(lootType), before);
            Assert.AreEqual(survivors, troops.GetCount("heavy_infantry_t1"));

            world.Clock.Advance(MarchService.RespawnSeconds);
            Assert.IsFalse(marches.IsCleared(node), "the place fills with zombies again");
        }

        [Test]
        public void Fight_DefeatLosesTheArmyAndGivesNothing()
        {
            WorldNode boss = WorldMap.Nodes.OrderByDescending(n => n.kind == WorldNodeKind.MutantBoss ? n.level : -1).First();
            Assert.AreEqual(WorldNodeKind.MutantBoss, boss.kind);
            // The boss may be hidden by the fog; widen the explored radius for this test.
            world.Data.world.exploredRadius = WorldMap.MaxRadius;
            long gold = world.Get(ResourceType.Gold);
            Assert.AreEqual(MarchBlockReason.None, marches.Dispatch(boss.id, Army("recruit_t1", 3), out MarchData march));
            world.Clock.Advance(march.arriveUtc - world.Clock.Now);
            marches.Process();
            Assert.IsFalse(marches.Marches[0].victory);
            world.Clock.Advance(100_000);
            marches.Process();
            Assert.AreEqual(0, marches.Marches.Count);
            Assert.AreEqual(0, troops.GetCount("recruit_t1"));
            Assert.AreEqual(gold, world.Get(ResourceType.Gold));
            Assert.AreEqual(WorldMap.MaxRadius, marches.ExploredRadius);
        }

        // ---------------------------------------------------------------- radar

        [Test]
        public void Radar_NeedsTheBuildingAndLevelDecidesMissions()
        {
            Assert.IsFalse(radar.EnsureMissions());
            Assert.AreEqual(RadarBlockReason.RadarMissing, radar.Refresh(true));
            Assert.AreEqual(RadarBlockReason.RadarMissing, radar.Run("x", out _));

            radarLevel = 1;
            Assert.IsTrue(radar.EnsureMissions());
            Assert.AreEqual(radar.MissionCount, radar.Missions.Count);
            Assert.IsTrue(radar.Missions.All(m => m.difficulty >= 1 && m.difficulty <= radar.MaxDifficulty));
            Assert.IsFalse(radar.EnsureMissions(), "not due yet");

            radarLevel = 9;
            Assert.GreaterOrEqual(radar.MissionCount, 5);
            Assert.AreEqual(5, radar.MaxDifficulty);
            Assert.AreEqual(RadarBlockReason.RefreshNotReady, radar.Refresh(false));
            long energy = world.Get(ResourceType.Energy);
            Assert.AreEqual(RadarBlockReason.None, radar.Refresh(true));
            Assert.AreEqual(energy - RadarService.RefreshEnergyCost, world.Get(ResourceType.Energy));
            world.Clock.Advance(RadarService.RefreshSeconds + 1);
            Assert.IsTrue(radar.EnsureMissions());
        }

        [Test]
        public void Radar_MissionCostsEnergyPaysRewardsAndCannotRepeat()
        {
            radarLevel = 1;
            radar.EnsureMissions();
            troops.AddTroops("heavy_infantry_t1", 40);
            squad.SetTroops("heavy_infantry_t1", 40, CombatRow.Front);
            RadarMissionData mission = radar.Missions.OrderBy(m => m.difficulty).First();
            mission.kind = (int)RadarMissionKind.ZombieHunt;
            mission.difficulty = 1;
            long energy = world.Get(ResourceType.Energy);
            long gold = world.Get(ResourceType.Gold);

            Assert.AreEqual(RadarBlockReason.None, radar.Run(mission.missionId, out BattleReportData report));
            Assert.IsTrue(report.victory);
            Assert.AreEqual(energy - RadarService.EnergyCost(1), world.Get(ResourceType.Energy));
            Assert.Greater(world.Get(ResourceType.Gold), gold);
            Assert.IsTrue(mission.done);
            Assert.AreEqual(1, world.Data.world.radarMissionsDone);
            Assert.AreEqual(RadarBlockReason.AlreadyDone, radar.Run(mission.missionId, out _));
        }

        [Test]
        public void Radar_RejectsEmptySquadAndMissingEnergyWithoutCharging()
        {
            radarLevel = 1;
            radar.EnsureMissions();
            string id = radar.Missions[0].missionId;
            Assert.AreEqual(RadarBlockReason.EmptySquad, radar.Run(id, out _));

            troops.AddTroops("recruit_t1", 10);
            squad.SetTroops("recruit_t1", 10, CombatRow.Front);
            world.Set(ResourceType.Energy, 1);
            Assert.AreEqual(RadarBlockReason.NotEnoughEnergy, radar.Run(id, out _));
            Assert.AreEqual(1, world.Get(ResourceType.Energy));
            Assert.AreEqual(10, troops.GetCount("recruit_t1"));
            Assert.IsFalse(radar.Missions[0].done);
        }

        [Test]
        public void Radar_EveryKindHasEnemiesAndRewards()
        {
            radarLevel = 5;
            foreach (RadarMissionKind kind in System.Enum.GetValues(typeof(RadarMissionKind)))
            {
                Assert.IsNotEmpty(radar.Enemies(kind, 3), kind.ToString());
                Assert.IsTrue(radar.Rewards(kind, 3).All(r => r.amount > 0), kind.ToString());
                Assert.Greater(radar.Rewards(kind, 5)[0].amount, radar.Rewards(kind, 1)[0].amount, kind.ToString());
            }
        }

        // ---------------------------------------------------------------- research affects combat

        [Test]
        public void Research_RaisesSquadAttackDefenseAndHealth()
        {
            troops.AddTroops("recruit_t1", 10);
            squad.SetTroops("recruit_t1", 10, CombatRow.Front);
            CombatGroup baseGroup = squad.BuildCombatGroups().First();
            world.Data.world.research.Add(new ResearchLevelData { techId = "weapons", level = 5 });
            world.Data.world.research.Add(new ResearchLevelData { techId = "armor", level = 5 });
            world.Data.world.research.Add(new ResearchLevelData { techId = "tactics", level = 5 });
            CombatGroup boosted = squad.BuildCombatGroups().First();
            Assert.Greater(boosted.attack, baseGroup.attack);
            Assert.Greater(boosted.defense, baseGroup.defense);
            Assert.Greater(boosted.hpPerUnit, baseGroup.hpPerUnit);
        }

        // ---------------------------------------------------------------- save

        [Test]
        public void Save_RoundTripKeepsMarchesResearchAndRadar()
        {
            labLevel = 1;
            radarLevel = 1;
            research.Start("weapons");
            radar.EnsureMissions();
            WorldNode node = NearestVisible(n => n.IsGatherable);
            marches.Dispatch(node.id, Army("recruit_t1", 10), out _);

            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.IsTrue(copy.world.hasResearchJob);
            Assert.AreEqual("weapons", copy.world.researchJob.techId);
            Assert.AreEqual(1, copy.world.marches.Count);
            Assert.AreEqual(10, copy.world.marches[0].troops[0].count);
            Assert.AreEqual(radar.MissionCount, copy.world.radarMissions.Count);
        }

        [Test]
        public void Migration_V8ToV9_StartsWithAnEmptyWorldAndKeepsEverything()
        {
            PlayerData data = world.Data;
            data.world = null;
            long food = world.Get(ResourceType.Food);
            SaveMigration.Migrate(data, 8, TestWorld.StartTime);
            Assert.IsNotNull(data.world);
            Assert.AreEqual(WorldMap.StartRadius, data.world.exploredRadius);
            Assert.AreEqual(0, data.world.marches.Count);
            Assert.IsFalse(data.world.hasResearchJob);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(16, SaveService.CurrentVersion);
        }

        [Test]
        public void Sanitize_RepairsBrokenWorldData()
        {
            WorldNode node = NearestVisible(n => n.IsGatherable);
            world.Data.world.exploredRadius = 999;
            world.Data.world.research.Add(new ResearchLevelData { techId = "ghost", level = 3 });
            world.Data.world.research.Add(new ResearchLevelData { techId = "weapons", level = 99 });
            world.Data.world.nodes.Add(new WorldNodeState { nodeId = "ghost" });
            world.Data.world.hasResearchJob = true;
            world.Data.world.researchJob = new ResearchJobData { techId = "ghost" };
            world.Data.world.marches.Add(new MarchData { nodeId = node.id });
            world.Data.world.marches.Add(new MarchData { nodeId = node.id });
            world.Data.world.marches.Add(new MarchData { nodeId = "ghost" });

            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(WorldMap.MaxRadius, world.Data.world.exploredRadius);
            Assert.AreEqual(1, world.Data.world.research.Count);
            Assert.AreEqual(5, world.Data.world.research[0].level);
            Assert.AreEqual(0, world.Data.world.nodes.Count);
            Assert.IsFalse(world.Data.world.hasResearchJob);
            Assert.AreEqual(1, world.Data.world.marches.Count);
            Assert.IsFalse(string.IsNullOrEmpty(world.Data.world.marches[0].marchId));
        }
    }
}
