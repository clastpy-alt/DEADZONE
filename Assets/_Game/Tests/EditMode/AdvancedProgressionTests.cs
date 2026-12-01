using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 05.5: Headquarters requirements, no progress lock-out, T1-T10 unlocks and research effects on the real systems.</summary>
    public sealed class AdvancedProgressionTests
    {
        private TestWorld world;

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world = TestWorld.Create();
        }

        [TearDown]
        public void TearDown()
        {
            world.Cleanup();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
        }

        // ---------------------------------------------------------------- Headquarters rules

        [Test]
        public void HqRules_FollowTheDesignTable()
        {
            BuildingDatabase db = BuildingDatabase.Load();
            for (int target = 2; target <= 3; target++) Assert.IsEmpty(HeadquartersRules.For(db, target), "HQ " + target);
            for (int target = 4; target <= 35; target++)
            {
                List<BuildingRequirement> rules = HeadquartersRules.For(db, target);
                Assert.AreEqual(2, rules.Count, "HQ " + target + ": main building plus one second building");
                Assert.IsTrue(rules.All(r => r.level == target - 1), "required buildings are one level below the target");
                Assert.AreEqual(2, rules.Select(r => r.buildingId).Distinct().Count());
                BuildingType main = target >= 10 ? BuildingType.ResearchLaboratory : BuildingType.SteelFactory;
                Assert.AreEqual(main, db.Get(rules[0].buildingId).type, "HQ " + target);
                Assert.IsTrue(rules.All(r => db.Get(r.buildingId).IsFunctional), "only functional buildings are required");
                Assert.AreNotEqual(BuildingType.Headquarters, db.Get(rules[1].buildingId).type);
            }
        }

        [Test]
        public void HqRules_SecondBuildingRotatesThroughSeveralBuildings()
        {
            BuildingDatabase db = BuildingDatabase.Load();
            var early = Enumerable.Range(4, 6).Select(t => db.Get(HeadquartersRules.For(db, t)[1].buildingId).type).Distinct().ToList();
            var late = Enumerable.Range(10, 26).Select(t => db.Get(HeadquartersRules.For(db, t)[1].buildingId).type).Distinct().ToList();
            Assert.GreaterOrEqual(early.Count, 3);
            Assert.GreaterOrEqual(late.Count, 4);
            Assert.IsEmpty(HeadquartersRules.For(null, 10));
        }

        [Test]
        public void HqUpgrade_IsBlockedUntilTheRequiredBuildingsAreHighEnough()
        {
            BuildingDatabase db = BuildingDatabase.Load();
            GameConfig config = GameConfig.Load();
            var data = PlayerData.CreateNew(config, TestWorld.StartTime);
            foreach (ResourceType t in System.Enum.GetValues(typeof(ResourceType))) data.resources.Add(new ResourceAmount { type = t, amount = 10_000_000 });
            var clock = new FakeClock(TestWorld.StartTime);
            ResourceWalletHolder holder = ResourceWalletHolder.Create(data, config, db, clock);

            foreach (BuildingInstanceData b in data.buildings) b.level = 3;
            Assert.AreEqual(UpgradeBlockReason.None, holder.Upgrades.CheckUpgrade("headquarters").reason, "HQ 4: Steel Factory 3 and the second building 3 are there");

            data.buildings.Find(b => b.buildingId == "steel_factory").level = 2;
            UpgradeCheck blocked = holder.Upgrades.CheckUpgrade("headquarters");
            Assert.AreEqual(UpgradeBlockReason.RequirementNotMet, blocked.reason);
            Assert.IsTrue(blocked.unmetRequirements.Any(r => r.buildingId == "steel_factory" && r.level == 3));
        }

        // ---------------------------------------------------------------- no lock-out

        /// <summary>
        /// Plays the upgrade rules to the end with unlimited time and resources: every functional building must reach its maximum level, so no
        /// requirement chain or storage limit can stop progress for ever.
        /// </summary>
        [Test]
        public void Progress_NeverLocksOut_EveryFunctionalBuildingReachesItsMaximum()
        {
            BuildingDatabase db = BuildingDatabase.Load();
            GameConfig config = GameConfig.Load();
            var levels = new Dictionary<string, int>();
            foreach (BuildingDefinition d in db.definitions) if (d != null) levels[d.buildingId] = 0;
            foreach (GameConfig.StartingBuilding start in config.startingBuildings) levels[start.buildingId] = start.level;

            long Capacity(ResourceType type)
            {
                long bonus = 0;
                if (type == ResourceType.Food || type == ResourceType.Wood || type == ResourceType.Steel || type == ResourceType.Fuel)
                {
                    foreach (BuildingDefinition d in db.definitions)
                        if (d != null && d.production.storageIsGlobal && levels[d.buildingId] > 0) bonus += d.GetLevel(levels[d.buildingId])?.storageCapacity ?? 0;
                }
                return config.GetCapacity(type) + bonus;
            }

            bool progressed = true;
            int steps = 0;
            while (progressed && steps++ < 5000)
            {
                progressed = false;
                foreach (BuildingDefinition d in db.definitions)
                {
                    if (d == null || !d.IsFunctional || levels[d.buildingId] < 1 || levels[d.buildingId] >= d.maxLevel) continue;
                    BuildingLevelData target = d.GetLevel(levels[d.buildingId] + 1);
                    if (target == null) continue;
                    var requirements = new List<BuildingRequirement>(target.requirements);
                    if (d.IsHeadquarters) requirements.AddRange(HeadquartersRules.For(db, target.level));
                    if (!requirements.All(r => levels[r.buildingId] >= r.level)) continue;
                    if (target.upgradeCost.Any(c => c.amount > Capacity(c.type))) continue;
                    levels[d.buildingId]++;
                    progressed = true;
                }
            }

            var stuck = db.definitions.Where(d => d != null && d.IsFunctional && levels[d.buildingId] < d.maxLevel).Select(d => d.buildingId + "@" + levels[d.buildingId]).ToList();
            Assert.IsEmpty(stuck, "stuck buildings: " + string.Join(", ", stuck));
            Assert.AreEqual(35, levels["headquarters"]);
        }

        [Test]
        public void ExistingSavesKeepTheirLevels_RulesOnlyGateNewUpgrades()
        {
            BuildingDatabase db = BuildingDatabase.Load();
            GameConfig config = GameConfig.Load();
            PlayerData data = PlayerData.CreateNew(config, TestWorld.StartTime);
            data.buildings.Find(b => b.buildingId == "headquarters").level = 12; // far above what the new rules would allow with level-1 buildings
            string json = JsonUtility.ToJson(data);
            PlayerData loaded = JsonUtility.FromJson<PlayerData>(json);
            SaveMigration.Sanitize(loaded, TestWorld.StartTime);
            Assert.AreEqual(12, loaded.buildings.Find(b => b.buildingId == "headquarters").level);
            Assert.IsNotEmpty(HeadquartersRules.For(db, 13));
        }

        // ---------------------------------------------------------------- T1-T10

        private TroopService Troops(int hq, int barracks, int researchLevel)
        {
            return new TroopService(world.Data, world.Wallet, world.Clock, type => type == BuildingType.Headquarters ? hq : type == BuildingType.Barracks ? barracks : 0, 80, 1, () => { })
            {
                ResearchLevel = id => id == TroopCatalog.EliteResearchId ? researchLevel : 0
            };
        }

        [Test]
        public void UnlockTable_GrowsWithEveryTierAndEndsAtT10()
        {
            for (int tier = 2; tier <= 10; tier++)
            {
                Assert.GreaterOrEqual(TroopCatalog.RequiredBuildingLevel(tier), TroopCatalog.RequiredBuildingLevel(tier - 1));
                Assert.GreaterOrEqual(TroopCatalog.RequiredHeadquarters(tier), TroopCatalog.RequiredHeadquarters(tier - 1));
                Assert.LessOrEqual(TroopCatalog.RequiredBuildingLevel(tier), 35, "must be reachable");
                Assert.LessOrEqual(TroopCatalog.RequiredHeadquarters(tier), 35);
            }
            Assert.GreaterOrEqual(TroopCatalog.RequiredHeadquarters(10), 30);
        }

        [Test]
        public void T10_NeedsHeadquarters30BarracksAndTheEliteResearch()
        {
            TroopDefinition t10 = TroopCatalog.Get("recruit_t10");
            Assert.AreEqual(TrainBlockReason.HeadquartersTooLow, Troops(29, 35, 5).UnlockReason(t10));
            Assert.AreEqual(TrainBlockReason.BuildingLevelTooLow, Troops(30, t10.requiredBuildingLevel - 1, 5).UnlockReason(t10));
            Assert.AreEqual(TrainBlockReason.ResearchMissing, Troops(30, 35, TroopCatalog.EliteResearchLevel - 1).UnlockReason(t10));
            Assert.AreEqual(TrainBlockReason.None, Troops(30, 35, TroopCatalog.EliteResearchLevel).UnlockReason(t10));
        }

        [Test]
        public void T4ToT9_NeedOnlyTheHeadquartersAndBuildingLevels()
        {
            TroopDefinition t6 = TroopCatalog.Get("recruit_t6");
            Assert.AreEqual(TrainBlockReason.None, Troops(t6.requiredHeadquarters, t6.requiredBuildingLevel, 0).UnlockReason(t6));
            Assert.AreEqual(TrainBlockReason.HeadquartersTooLow, Troops(t6.requiredHeadquarters - 1, t6.requiredBuildingLevel, 0).UnlockReason(t6));
        }

        [Test]
        public void Promotion_ToAHigherTierFollowsTheSameUnlocks()
        {
            world.Set(ResourceType.Food, 10_000_000);
            world.Set(ResourceType.Steel, 10_000_000);
            TroopService locked = Troops(3, 13, 0);
            locked.AddTroops("recruit_t3", 5);
            Assert.AreEqual(TrainBlockReason.HeadquartersTooLow, locked.Promote("recruit_t3", 1));

            TroopService open = Troops(12, 13, 0);
            open.AddTroops("recruit_t3", 5);
            Assert.AreEqual(TrainBlockReason.None, open.Promote("recruit_t3", 2));
            Assert.AreEqual(2, open.GetCount("recruit_t4"));
        }

        [Test]
        public void TrainingSpeedResearchShortensNewBatches()
        {
            world.Set(ResourceType.Food, 1_000_000);
            world.Set(ResourceType.Steel, 1_000_000);
            TroopService plain = Troops(1, 1, 0);
            plain.Train("recruit_t1", 10);
            long normal = plain.Queue[0].endUtc - plain.Queue[0].startUtc;
            plain.Cancel(plain.Queue[0].jobId);

            plain.TrainingSpeed = () => 2.0;
            plain.Train("recruit_t1", 10);
            Assert.AreEqual(normal / 2, plain.Queue[0].endUtc - plain.Queue[0].startUtc);
        }

        // ---------------------------------------------------------------- research effects reach the systems

        [Test]
        public void ResearchHas30FunctionalTechnologiesEachWithARealEffect()
        {
            Assert.AreEqual(ResearchCatalog.TargetTechnologies, ResearchCatalog.Definitions.Count);
            Assert.AreEqual(11, ResearchCatalog.Definitions.Select(d => d.category).Distinct().Count()); // 10 legacy + Seasonal
            Assert.IsTrue(ResearchCatalog.Definitions.All(d => d.percentPerLevel > 0 && d.maxLevel >= 3 && Deadzone.Core.Loc.Has(d.nameKey)));
            foreach (ResearchDefinition d in ResearchCatalog.Definitions.Where(d => d.prerequisiteId != null))
                Assert.IsNotNull(ResearchCatalog.Get(d.prerequisiteId), d.techId);
            Assert.IsNotNull(ResearchCatalog.Get(TroopCatalog.EliteResearchId));
            Assert.IsTrue(ResearchCatalog.Definitions.Any(d => d.techId == "gathering") && ResearchCatalog.Definitions.Any(d => d.techId == "weapons"), "PHASE 05 technologies kept");
            foreach (ResearchEffect effect in System.Enum.GetValues(typeof(ResearchEffect)))
                Assert.IsTrue(ResearchCatalog.Definitions.Any(d => d.effect == effect), effect + " is researchable");
            Assert.Greater(ResearchCatalog.Cost(2, 3)[0].amount, ResearchCatalog.Cost(2, 1)[0].amount);
        }

        [Test]
        public void ProductionResearchRaisesWhatBuildingsProduce()
        {
            BuildingInstanceData farm = world.Buildings.GetInstance(TestWorld.Farm);
            long perHour = world.Buildings.GetProductionPerHour(TestWorld.Farm);
            Assert.Greater(perHour, 0);
            world.Buildings.ProductionMultiplier = () => 1.5;
            Assert.AreEqual((long)(perHour * 1.5), world.Buildings.GetProductionPerHour(TestWorld.Farm));

            world.Buildings.Accrue(farm, farm.productionAnchorUtc + 3600);
            Assert.AreEqual((long)(perHour * 1.5), farm.storedAmount);
        }

        [Test]
        public void HealingResearchShortensTheHospitalQueue()
        {
            world.Set(ResourceType.Food, 100_000);
            world.Set(ResourceType.Steel, 100_000);
            var troops = new TroopService(world.Data, world.Wallet, world.Clock, t => 1, 80, 1, () => { });
            var hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
            hospital.ReceiveCasualties("recruit_t1", 40);
            hospital.Heal("recruit_t1", 10);
            long normal = hospital.Queue[0].endUtc - hospital.Queue[0].startUtc;
            hospital.Cancel(hospital.Queue[0].jobId);

            hospital.HealingSpeed = () => 2.0;
            hospital.Heal("recruit_t1", 10);
            Assert.AreEqual(normal / 2, hospital.Queue[0].endUtc - hospital.Queue[0].startUtc);
        }

        [Test]
        public void EventPointsResearchRaisesEventPoints()
        {
            string json = "{ \"events\": [ { \"id\": \"e\", \"counter\": \"zombies_killed\", \"pointsPerUnit\": 10, \"anchorUtc\": " + (TestWorld.StartTime - 10)
                + ", \"durationHours\": 24, \"claimHours\": 1, \"repeatDays\": 0, \"milestones\": [ { \"points\": 1, \"rewards\": [ { \"resource\": \"Gold\", \"amount\": 5 } ] } ] } ] }";
            ProgressTracker.Ensure(world.Data);
            using (var tracker = new ProgressTracker(world.Data, world.Wallet, () => { }))
            {
                var events = new EventService(world.Data, tracker, EventCatalog.Parse(json), () => world.Clock.Now, () => { });
                events.Observe();
                GameStats.Add(StatKeys.ZombiesKilled, 10);
                Assert.AreEqual(100, events.GetInstances()[0].points);
                events.PointMultiplier = () => 1.2;
                Assert.AreEqual(120, events.GetInstances()[0].points);
            }
        }

        [Test]
        public void BattleRewardsFollowTheRewardResearch()
        {
            // The stage reward formula scales every non-diamond reward; verified through the public multiplier hook.
            var heroDb = ScriptableObject.CreateInstance<Deadzone.Heroes.HeroDatabase>();
            try
            {
                var heroes = new Deadzone.Heroes.HeroManager(world.Data, heroDb, world.Wallet, () => { });
                var troops = new TroopService(world.Data, world.Wallet, world.Clock, t => 1, 80, 1, () => { });
                var squad = new SquadService(world.Data, heroes, troops, () => { });
                var hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
                var battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, t => 1, () => { });
                world.Set(ResourceType.Energy, 1000);

                long Win()
                {
                    troops.AddTroops("recruit_t1", 50 - troops.GetCount("recruit_t1"));
                    squad.SetTroops("recruit_t1", 50, CombatRow.Front);
                    long before = world.Get(ResourceType.Food);
                    battles.Progress.clearedStage = 0;
                    Assert.AreEqual(BattleBlockReason.None, battles.FightStage(1, out BattleReportData report));
                    Assert.IsTrue(report.victory);
                    return world.Get(ResourceType.Food) - before;
                }

                long plain = Win();
                battles.RewardMultiplier = () => 2.0;
                Assert.AreEqual(plain * 2, Win());
            }
            finally { Object.DestroyImmediate(heroDb); }
        }

        [Test]
        public void TroopGroupsGetBranchCritAndBioDefenseFromResearch()
        {
            TroopDefinition infantry = TroopCatalog.Get("recruit_t1");
            TroopDefinition tank = TroopCatalog.Get("light_tank_t1");
            TroopDefinition artillery = TroopCatalog.Get("artillery_t1");
            System.Func<ResearchEffect, double> research = e =>
                e == ResearchEffect.InfantryAttack ? 1.5 : e == ResearchEffect.ArmorAttack ? 1.3 : e == ResearchEffect.AirAttack ? 1.2 :
                e == ResearchEffect.CriticalChance ? 1.04 : e == ResearchEffect.BioDefense ? 1.3 : 1.0;

            CombatGroup g1 = CombatGroup.FromTroop(infantry, 10, CombatRow.Front);
            double attack1 = g1.attack, crit1 = g1.critChancePercent;
            ResearchEffects.Apply(g1, infantry, research);
            Assert.AreEqual(attack1 * 1.5, g1.attack, 1e-9);
            Assert.AreEqual(crit1 + 4, g1.critChancePercent, 1e-9);
            Assert.AreEqual(0.3, g1.debuffResistance, 1e-9);

            CombatGroup g2 = CombatGroup.FromTroop(tank, 10, CombatRow.Front);
            double attack2 = g2.attack;
            ResearchEffects.Apply(g2, tank, research);
            Assert.AreEqual(attack2 * 1.3, g2.attack, 1e-9);

            CombatGroup g3 = CombatGroup.FromTroop(artillery, 10, CombatRow.Back);
            double attack3 = g3.attack;
            ResearchEffects.Apply(g3, artillery, research);
            Assert.AreEqual(attack3 * 1.2, g3.attack, 1e-9, "artillery uses the air research");
        }

        [Test]
        public void BioDefense_ReducesTheToxicDebuff()
        {
            double Taken(double resistance)
            {
                CombatGroup troop = CombatGroup.FromTroop(TroopCatalog.Get("heavy_infantry_t1"), 200, CombatRow.Front);
                troop.debuffResistance = resistance;
                troop.critChancePercent = 0;
                CombatGroup zombie = CombatGroup.FromZombie(ZombieKind.ToxicInfected, 60, 1);
                zombie.critChancePercent = 0;
                CombatResult result = CombatEngine.Run(new List<CombatGroup> { troop }, new List<CombatGroup> { zombie }, 4);
                return result.groups.First(g => g.side == CombatSide.Zombie).damageTaken / System.Math.Max(1, result.rounds);
            }
            // A weaker debuff keeps the troops hitting harder, so the zombies take more damage per round.
            Assert.GreaterOrEqual(Taken(0.9), Taken(0.0));
        }

        [Test]
        public void Save_V11StillLoadsAndKeepsOldResearchLevels()
        {
            world.Data.world.research.Add(new ResearchLevelData { techId = "gathering", level = 3 });
            world.Data.world.research.Add(new ResearchLevelData { techId = "armor", level = 2 });
            world.Data.world.research.Add(new ResearchLevelData { techId = "fortify", level = 1 });
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);
            Assert.AreEqual(3, world.Data.world.research.Count, "all PHASE 05 technology ids still exist");
        }
    }

    /// <summary>Small helper that builds the real upgrade service the way Game does.</summary>
    internal sealed class ResourceWalletHolder
    {
        public Deadzone.Economy.ResourceWallet Wallet;
        public BuildingManager Buildings;
        public BuildingUpgradeService Upgrades;

        public static ResourceWalletHolder Create(PlayerData data, GameConfig config, BuildingDatabase db, IGameClock clock)
        {
            var holder = new ResourceWalletHolder();
            holder.Wallet = new Deadzone.Economy.ResourceWallet(data, type => 100_000_000L);
            holder.Buildings = new BuildingManager(data, db, holder.Wallet, clock, config);
            holder.Upgrades = new BuildingUpgradeService(data, holder.Buildings, holder.Wallet, config, () => { });
            return holder;
        }
    }
}
