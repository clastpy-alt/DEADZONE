using System;
using Deadzone.Data;
using Deadzone.Drones;

namespace Deadzone.SaveSystem
{
    /// <summary>Upgrades older save payloads to the current format without losing data. Pure and unit-testable.</summary>
    public static class SaveMigration
    {
        public static void Migrate(PlayerData data, int fromVersion, long nowUtc)
        {
            if (fromVersion < 2) MigrateV1ToV2(data, nowUtc);
            if (fromVersion < 3) MigrateV2ToV3(data);
            if (fromVersion < 4) MigrateV3ToV4(data);
            if (fromVersion < 5) MigrateV4ToV5(data);
            if (fromVersion < 6) data.lastFreeRecruitmentDay = 0;
            if (fromVersion < 7) MigrateV6ToV7(data);
            if (fromVersion < 8) MigrateV7ToV8(data);
            if (fromVersion < 9) EnsureWorldData(data);
            if (fromVersion < 10) Progress.ProgressTracker.Ensure(data);
            if (fromVersion < 11) EnsureShopData(data);
            if (fromVersion < 12) EnsureAllianceData(data);
            if (fromVersion < 13) EnsureTerritoryData(data);
            if (fromVersion < 14) EnsureSeasonData(data);
            if (fromVersion < 15) EnsureFuelRunData(data);
            if (fromVersion < 16) MigrateV15ToV16(data);
        }

        /// <summary>Version 16: legacy Diamonds balances merge into Gold (enum id 5 kept for old payloads only).</summary>
        private static void MigrateV15ToV16(PlayerData data)
        {
            if (data.resources == null) data.resources = new System.Collections.Generic.List<ResourceAmount>();
            MergeDiamondsIntoGold(data.resources);

            if (data.constructionQueue != null)
                foreach (Buildings.ConstructionJobData job in data.constructionQueue)
                    if (job?.paid != null) MergeDiamondsIntoGold(job.paid);
            if (data.trainingQueue != null)
                foreach (Troops.TrainingJobData job in data.trainingQueue)
                    if (job?.paid != null) MergeDiamondsIntoGold(job.paid);
            if (data.healingQueue != null)
                foreach (Combat.HealingJobData job in data.healingQueue)
                    if (job?.paid != null) MergeDiamondsIntoGold(job.paid);
            if (data.world?.marches != null)
                foreach (World.MarchData march in data.world.marches)
                    if (march?.loot != null) MergeDiamondsIntoGold(march.loot);
        }

        private static void MergeDiamondsIntoGold(System.Collections.Generic.List<ResourceAmount> resources)
        {
            long diamonds = 0;
            for (int i = resources.Count - 1; i >= 0; i--)
            {
                if (resources[i].type != ResourceType.Diamonds) continue;
                diamonds += Math.Max(0, resources[i].amount);
                resources.RemoveAt(i);
            }
            if (diamonds <= 0) return;
            ResourceAmount gold = resources.Find(r => r.type == ResourceType.Gold);
            if (gold != null) gold.amount = Math.Max(0, gold.amount) + diamonds;
            else resources.Add(new ResourceAmount { type = ResourceType.Gold, amount = diamonds });
        }

        /// <summary>
        /// Version 1 had no buildings or timestamps. The starting base is added at level 1 with the production
        /// anchor set to 'now', so a migrated save neither loses nor gains resources.
        /// </summary>
        private static void MigrateV1ToV2(PlayerData data, long nowUtc)
        {
            if (data.buildings == null) data.buildings = new System.Collections.Generic.List<Buildings.BuildingInstanceData>();
            if (data.constructionQueue == null) data.constructionQueue = new System.Collections.Generic.List<Buildings.ConstructionJobData>();

            PlayerData.AddStartingBuildings(data, GameConfig.DefaultStartingBuildings(), nowUtc);
            if (data.lastLoginUtc <= 0) data.lastLoginUtc = nowUtc;
            if (data.lastSeenUtc <= 0) data.lastSeenUtc = nowUtc;
        }

        /// <summary>
        /// Version 3 added heroes. Older saves simply have an empty list; the starting heroes are added by the game at start-up
        /// (HeroManager.AddStartingHeroes), so no resources, levels or power are lost or invented here.
        /// </summary>
        private static void MigrateV2ToV3(PlayerData data)
        {
            if (data.heroes == null) data.heroes = new System.Collections.Generic.List<Heroes.HeroInstanceData>();
        }

        /// <summary>
        /// Version 4 added the inventory. Older saves get an empty list and starterItemsReceived = false; the game then gives the
        /// starting test items exactly once at start-up (InventoryService.AddStarterItems).
        /// </summary>
        private static void MigrateV3ToV4(PlayerData data)
        {
            if (data.inventory == null) data.inventory = new System.Collections.Generic.List<Inventory.InventoryItemData>();
        }

        /// <summary>Version 5 added equipment. Older saves get an empty list; the starting pieces are given once at start-up.</summary>
        private static void MigrateV4ToV5(PlayerData data)
        {
            if (data.equipment == null) data.equipment = new System.Collections.Generic.List<Equipment.EquipmentInstanceData>();
        }

        /// <summary>Version 7 added troops and the training queue. Older saves start with none; nothing is invented or lost.</summary>
        private static void MigrateV6ToV7(PlayerData data)
        {
            if (data.troops == null) data.troops = new System.Collections.Generic.List<Troops.TroopStackData>();
            if (data.trainingQueue == null) data.trainingQueue = new System.Collections.Generic.List<Troops.TrainingJobData>();
        }

        /// <summary>Version 8 added the squad, hospital, battle reports and combat progress. Older saves start empty; nothing is lost.</summary>
        private static void MigrateV7ToV8(PlayerData data)
        {
            EnsureCombatData(data);
        }

        private static void EnsureFuelRunData(PlayerData data)
        {
            if (data.world == null) data.world = new World.WorldProgressData();
            if (data.world.fuelRun == null) data.world.fuelRun = new World.FuelRunProgressData();
            World.FuelRunProgressData f = data.world.fuelRun;
            if (f.run == null) f.run = new World.FuelRunData();
            if (f.threat == null) f.threat = new World.FuelThreatData();
            if (f.result == null) f.result = new World.FuelRunResultData();
            if (f.parts == null) f.parts = new System.Collections.Generic.List<World.VehiclePartData>();
        }

        private static void SanitizeFuelRun(PlayerData data)
        {
            EnsureFuelRunData(data);
            World.FuelRunProgressData f = data.world.fuelRun;
            if (f.hasRun && (World.FuelRunCatalog.Route(f.run.routeId) == null || World.FuelRunCatalog.Vehicle(f.run.vehicleId) == null || f.run.delivered)) f.hasRun = false;
            if (f.hasRun) { f.run.fuelReward = Math.Max(0, f.run.fuelReward); f.run.scrapReward = Math.Max(0, f.run.scrapReward); }
            if (f.hasThreat && (f.threat.wave < 1 || string.IsNullOrEmpty(f.threat.threatId))) f.hasThreat = false;
            if (f.hasThreat) f.threat.outcome = Math.Max(0, Math.Min(3, f.threat.outcome));
            f.runsDelivered = Math.Max(0, f.runsDelivered);
            f.threatsDefended = Math.Max(0, f.threatsDefended);
            f.parts.RemoveAll(p => p == null || World.FuelRunCatalog.Vehicle(p.vehicleId) == null || p.count <= 0);
            foreach (World.VehiclePartData p in f.parts) p.count = Math.Min(World.FuelRunCatalog.MaxPartsPerVehicle, p.count);
        }

        private static void EnsureSeasonData(PlayerData data)
        {
            if (data.season == null) data.season = new Season.SeasonSaveData();
            Season.SeasonSaveData s = data.season;
            if (s.convoys == null) s.convoys = new System.Collections.Generic.List<Season.ConvoyData>();
            if (s.front == null) s.front = new Season.SeasonFrontData();
            if (s.shop == null) s.shop = new System.Collections.Generic.List<Season.SeasonShopData>();
            if (s.milestonesClaimed == null) s.milestonesClaimed = new System.Collections.Generic.List<int>();
        }

        private static void SanitizeSeason(PlayerData data)
        {
            EnsureSeasonData(data);
            Season.SeasonSaveData s = data.season;
            if (s.points < 0) s.points = 0;
            if (s.crystals < 0) s.crystals = 0;
            s.convoys.RemoveAll(c => c == null || string.IsNullOrEmpty(c.convoyId) || c.troops == null);
            foreach (Season.ConvoyData c in s.convoys)
            {
                c.risk = Math.Max(0, Math.Min(2, c.risk));
                c.troops.RemoveAll(t => t == null || t.count <= 0 || Troops.TroopCatalog.Get(t.troopId) == null);
            }
            s.shop.RemoveAll(i => i == null || Array.Find(Season.SeasonalService.Shop, x => x.id == i.itemId) == null || i.count < 0);
            var shopIds = new System.Collections.Generic.HashSet<string>();
            s.shop.RemoveAll(i => !shopIds.Add(i.itemId));
            s.milestonesClaimed = new System.Collections.Generic.List<int>(new System.Collections.Generic.HashSet<int>(s.milestonesClaimed));
            s.milestonesClaimed.RemoveAll(i => i < 0 || i >= Season.SeasonalService.MilestonePoints.Length);
            if (s.front.hp < 0) s.front.hp = 0;
            if (s.front.hp > s.front.maxHp) s.front.hp = s.front.maxHp;
        }

        private static void EnsureTerritoryData(PlayerData data)
        {
            if (data.territory == null) data.territory = new Alliance.TerritorySaveData();
            if (data.territory.zones == null) data.territory.zones = new System.Collections.Generic.List<Alliance.TerritoryZoneData>();
            if (data.territory.fobs == null) data.territory.fobs = new System.Collections.Generic.List<Alliance.FobData>();
        }

        private static void SanitizeTerritory(PlayerData data)
        {
            EnsureTerritoryData(data);
            Alliance.TerritorySaveData t = data.territory;
            t.zones.RemoveAll(z => z == null || Alliance.TerritoryService.Index(z.zoneId) < 0);
            var zoneIds = new System.Collections.Generic.HashSet<string>();
            t.zones.RemoveAll(z => !zoneIds.Add(z.zoneId));
            foreach (Alliance.TerritoryZoneData z in t.zones)
            {
                if (z.owner == null) z.owner = "";
                if (z.garrison == null) z.garrison = new System.Collections.Generic.List<Troops.TroopStackData>();
                z.garrison.RemoveAll(g => g == null || g.count <= 0 || Troops.TroopCatalog.Get(g.troopId) == null);
            }
            t.fobs.RemoveAll(f => f == null || Alliance.TerritoryService.Index(f.zoneId) < 0);
            var fobIds = new System.Collections.Generic.HashSet<string>();
            t.fobs.RemoveAll(f => !fobIds.Add(f.zoneId));
            foreach (Alliance.FobData f in t.fobs) f.progress = Math.Max(0, Math.Min(f.progress, f.required));
            if (t.initialized && t.zones.Count != Alliance.TerritoryService.Columns * Alliance.TerritoryService.Rows) { t.initialized = false; t.zones.Clear(); }
            if (!data.alliance.joined) { t.initialized = false; t.zones.Clear(); t.fobs.Clear(); }
        }

        private static void EnsureAllianceData(PlayerData data)
        {
            if (data.alliance == null) data.alliance = new Alliance.AllianceSaveData();
            Alliance.AllianceSaveData a = data.alliance;
            if (a.members == null) a.members = new System.Collections.Generic.List<Alliance.AllianceMemberData>();
            if (a.aidRequests == null) a.aidRequests = new System.Collections.Generic.List<Alliance.AidRequestData>();
            if (a.helpedOthers == null) a.helpedOthers = new System.Collections.Generic.List<string>();
            if (a.techs == null) a.techs = new System.Collections.Generic.List<Alliance.AllianceTechData>();
            if (a.shop == null) a.shop = new System.Collections.Generic.List<Alliance.AllianceShopPurchaseData>();
            if (a.rally == null) a.rally = new Alliance.RallyData();
            if (a.rally.joined == null) a.rally.joined = new System.Collections.Generic.List<Troops.TroopStackData>();
            if (a.garrison == null) a.garrison = new System.Collections.Generic.List<Troops.TroopStackData>();
            if (a.reinforcements == null) a.reinforcements = new System.Collections.Generic.List<Alliance.ReinforcementData>();
            if (a.titan == null) a.titan = new Alliance.TitanHuntData();
            if (a.titan.damage == null) a.titan.damage = new System.Collections.Generic.List<Alliance.TitanDamageData>();
            if (a.reports == null) a.reports = new System.Collections.Generic.List<Alliance.AllianceReportData>();
        }

        private static void SanitizeAlliance(PlayerData data)
        {
            EnsureAllianceData(data);
            Alliance.AllianceSaveData a = data.alliance;
            a.members.RemoveAll(m => m == null || string.IsNullOrEmpty(m.memberId));
            var ids = new System.Collections.Generic.HashSet<string>();
            a.members.RemoveAll(m => !ids.Add(m.memberId));
            foreach (Alliance.AllianceMemberData m in a.members) m.rank = Math.Max(1, Math.Min(5, m.rank));
            if (a.joined && !a.members.Exists(m => m.isPlayer)) a.joined = false; // a broken membership is dropped, never half-kept
            if (!a.joined) { a.members.Clear(); a.aidRequests.Clear(); }
            a.techs.RemoveAll(t => t == null || t.level < 0 || Array.Find(Alliance.AllianceService.Techs, d => d.id == t.techId) == null);
            foreach (Alliance.AllianceTechData t in a.techs) t.level = Math.Min(t.level, Alliance.AllianceService.MaxTechLevel);
            a.garrison.RemoveAll(t => t == null || t.count <= 0 || Troops.TroopCatalog.Get(t.troopId) == null);
            a.rally.joined.RemoveAll(t => t == null || t.count <= 0 || Troops.TroopCatalog.Get(t.troopId) == null);
            a.reinforcements.RemoveAll(r => r == null || r.troops == null);
            if (a.reports.Count > 30) a.reports.RemoveRange(30, a.reports.Count - 30);
        }

        private static void EnsureShopData(PlayerData data)
        {
            if (data.shop == null) data.shop = new Shop.ShopSaveData();
            Shop.ShopSaveData s = data.shop;
            if (s.products == null) s.products = new System.Collections.Generic.List<Shop.ProductPurchaseData>();
            if (s.ledger == null) s.ledger = new System.Collections.Generic.List<Shop.PurchaseRecord>();
            if (s.passClaims == null) s.passClaims = new System.Collections.Generic.List<Shop.BattlePassClaimData>();
            if (s.passMissionBaselines == null) s.passMissionBaselines = new System.Collections.Generic.List<Progress.CounterData>();
            if (s.passMissionClaims == null) s.passMissionClaims = new System.Collections.Generic.List<string>();
            if (s.ownedCosmetics == null) s.ownedCosmetics = new System.Collections.Generic.List<string>();
        }

        private static void SanitizeShop(PlayerData data)
        {
            EnsureShopData(data);
            Shop.ShopSaveData s = data.shop;
            s.vipExperience = Math.Max(0, Math.Min(Shop.VipService.ExperienceFor(Shop.VipService.MaxLevel), s.vipExperience));
            data.vipLevel = Shop.VipService.LevelFor(s.vipExperience);
            if (s.refundDebtDiamonds < 0) s.refundDebtDiamonds = 0;
            if (s.passExperience < 0) s.passExperience = 0;
            s.products.RemoveAll(p => p == null || Shop.ShopCatalog.Get(p.productId) == null || p.count < 0);
            var productIds = new System.Collections.Generic.HashSet<string>();
            s.products.RemoveAll(p => !productIds.Add(p.productId));
            s.ledger.RemoveAll(r => r == null || string.IsNullOrEmpty(r.transactionId));
            var transactionIds = new System.Collections.Generic.HashSet<string>();
            s.ledger.RemoveAll(r => !transactionIds.Add(r.transactionId));
            s.passClaims.RemoveAll(c => c == null || c.level < 1 || c.level > Shop.BattlePassService.MaxLevel);
            var claimKeys = new System.Collections.Generic.HashSet<string>();
            s.passClaims.RemoveAll(c => !claimKeys.Add(c.level + (c.premium ? "p" : "f")));
            s.passMissionClaims = new System.Collections.Generic.List<string>(new System.Collections.Generic.HashSet<string>(s.passMissionClaims));
        }

        private static void SanitizeProgress(PlayerData data)
        {
            Progress.ProgressTracker.Ensure(data);
            Progress.ProgressSaveData p = data.progress;
            p.counters.RemoveAll(c => c == null || string.IsNullOrEmpty(c.key) || c.value < 0);
            var counterKeys = new System.Collections.Generic.HashSet<string>();
            p.counters.RemoveAll(c => !counterKeys.Add(c.key));
            p.quests.RemoveAll(q => q == null || Progress.QuestCatalog.Get(q.questId) == null);
            var questIds = new System.Collections.Generic.HashSet<string>();
            p.quests.RemoveAll(q => !questIds.Add(q.questId));
            p.events.RemoveAll(e => e == null || string.IsNullOrEmpty(e.instanceId));
            var eventIds = new System.Collections.Generic.HashSet<string>();
            p.events.RemoveAll(e => !eventIds.Add(e.instanceId));
            foreach (Progress.EventProgressData e in p.events)
            {
                if (e.claimedMilestones == null) e.claimedMilestones = new System.Collections.Generic.List<int>();
                e.claimedMilestones = new System.Collections.Generic.List<int>(new System.Collections.Generic.HashSet<int>(e.claimedMilestones));
            }
            p.armsRace.slices.RemoveAll(s => s == null || s.slice < 0 || s.baseline < 0);
            p.armsRace.claimed = new System.Collections.Generic.List<int>(new System.Collections.Generic.HashSet<int>(p.armsRace.claimed));
            if (p.redAlert.wave < 1) p.redAlert.wave = 1;
            if (p.redAlert.instanceId == null) p.redAlert.instanceId = "";
            if (p.daily.streak < 0) p.daily.streak = 0;
            if (p.daily.weeklyLogins < 0) p.daily.weeklyLogins = 0;
        }

        private static void EnsureWorldData(PlayerData data)
        {
            if (data.world == null) data.world = new World.WorldProgressData();
            if (data.world.nodes == null) data.world.nodes = new System.Collections.Generic.List<World.WorldNodeState>();
            if (data.world.marches == null) data.world.marches = new System.Collections.Generic.List<World.MarchData>();
            if (data.world.radarMissions == null) data.world.radarMissions = new System.Collections.Generic.List<World.RadarMissionData>();
            if (data.world.research == null) data.world.research = new System.Collections.Generic.List<World.ResearchLevelData>();
            data.world.exploredRadius = Math.Max(World.WorldMap.StartRadius, Math.Min(World.WorldMap.MaxRadius, data.world.exploredRadius));
            data.world.nodes.RemoveAll(n => n == null || World.WorldMap.Get(n.nodeId) == null);
            data.world.research.RemoveAll(r => r == null || World.ResearchCatalog.Get(r.techId) == null || r.level <= 0);
            foreach (World.ResearchLevelData r in data.world.research) r.level = Math.Min(r.level, World.ResearchCatalog.Get(r.techId).maxLevel);
            data.world.radarMissions.RemoveAll(m => m == null);
            if (data.world.hasResearchJob && (data.world.researchJob == null || World.ResearchCatalog.Get(data.world.researchJob.techId) == null))
            {
                data.world.hasResearchJob = false;
                data.world.researchJob = null;
            }
            var targeted = new System.Collections.Generic.HashSet<string>();
            data.world.marches.RemoveAll(m => m == null || World.WorldMap.Get(m.nodeId) == null || !targeted.Add(m.nodeId));
            foreach (World.MarchData m in data.world.marches)
            {
                if (string.IsNullOrEmpty(m.marchId)) m.marchId = Guid.NewGuid().ToString("N");
                if (m.troops == null) m.troops = new System.Collections.Generic.List<Troops.TroopStackData>();
                m.troops.RemoveAll(t => t == null || t.count <= 0 || Troops.TroopCatalog.Get(t.troopId) == null);
                if (m.loot == null) m.loot = new System.Collections.Generic.List<ResourceAmount>();
            }
        }

        private static void EnsureCombatData(PlayerData data)
        {
            if (data.squad == null) data.squad = new Combat.SquadData();
            if (data.squad.heroIds == null) data.squad.heroIds = new System.Collections.Generic.List<string>();
            if (data.squad.slots == null) data.squad.slots = new System.Collections.Generic.List<Combat.SquadSlotData>();
            if (data.injured == null) data.injured = new System.Collections.Generic.List<Troops.TroopStackData>();
            if (data.healingQueue == null) data.healingQueue = new System.Collections.Generic.List<Combat.HealingJobData>();
            if (data.battleReports == null) data.battleReports = new System.Collections.Generic.List<Combat.BattleReportData>();
            if (data.combat == null) data.combat = new Combat.CombatProgressData();
        }

        /// <summary>Repairs impossible values instead of rejecting the whole save.</summary>
        public static void Sanitize(PlayerData data, long nowUtc)
        {
            if (data.buildings == null) data.buildings = new System.Collections.Generic.List<Buildings.BuildingInstanceData>();
            if (data.constructionQueue == null) data.constructionQueue = new System.Collections.Generic.List<Buildings.ConstructionJobData>();

            data.buildings.RemoveAll(b => b == null || string.IsNullOrEmpty(b.buildingId));
            var seen = new System.Collections.Generic.HashSet<string>();
            data.buildings.RemoveAll(b => !seen.Add(b.buildingId));
            foreach (Buildings.BuildingInstanceData b in data.buildings)
            {
                if (string.IsNullOrEmpty(b.instanceId)) b.instanceId = b.buildingId;
                b.level = Math.Max(0, Math.Min(Buildings.BuildingDefinition.AbsoluteMaxLevel, b.level));
                if (b.storedAmount < 0) b.storedAmount = 0;
                if (b.productionAnchorUtc <= 0) b.productionAnchorUtc = nowUtc;
            }

            if (data.troops == null) data.troops = new System.Collections.Generic.List<Troops.TroopStackData>();
            if (data.trainingQueue == null) data.trainingQueue = new System.Collections.Generic.List<Troops.TrainingJobData>();
            EnsureCombatData(data);
            EnsureWorldData(data);
            SanitizeProgress(data);
            SanitizeShop(data);
            SanitizeAlliance(data);
            SanitizeTerritory(data);
            SanitizeSeason(data);
            SanitizeFuelRun(data);
            data.squad.heroIds.RemoveAll(string.IsNullOrEmpty);
            data.squad.slots.RemoveAll(s => s == null || Troops.TroopCatalog.Get(s.troopId) == null || s.count <= 0);
            if (data.squad.heroIds.Count > Combat.SquadService.MaxHeroes) data.squad.heroIds.RemoveRange(Combat.SquadService.MaxHeroes, data.squad.heroIds.Count - Combat.SquadService.MaxHeroes);
            data.injured.RemoveAll(t => t == null || Troops.TroopCatalog.Get(t.troopId) == null || t.count <= 0);
            data.healingQueue.RemoveAll(j => j == null || j.quantity <= 0 || Troops.TroopCatalog.Get(j.troopId) == null);
            foreach (Combat.HealingJobData job in data.healingQueue)
            {
                if (string.IsNullOrEmpty(job.jobId)) job.jobId = Guid.NewGuid().ToString("N");
                if (job.paid == null) job.paid = new System.Collections.Generic.List<ResourceAmount>();
            }
            data.battleReports.RemoveAll(r => r == null);
            if (data.combat.clearedStage < 0) data.combat.clearedStage = 0;
            if (data.combat.defenseWave < 1) data.combat.defenseWave = 1;
            data.troops.RemoveAll(t => t == null || Troops.TroopCatalog.Get(t.troopId) == null || t.count <= 0);
            var troopSeen = new System.Collections.Generic.HashSet<string>();
            data.troops.RemoveAll(t => !troopSeen.Add(t.troopId));
            var trainBuildings = new System.Collections.Generic.HashSet<Buildings.BuildingType>();
            data.trainingQueue.RemoveAll(j => j == null || j.quantity <= 0 || Troops.TroopCatalog.Get(j.troopId) == null
                || !trainBuildings.Add(Troops.TroopCatalog.Get(j.troopId).TrainingBuilding));
            foreach (Troops.TrainingJobData job in data.trainingQueue)
            {
                if (string.IsNullOrEmpty(job.jobId)) job.jobId = Guid.NewGuid().ToString("N");
                if (job.paid == null) job.paid = new System.Collections.Generic.List<ResourceAmount>();
            }

            // At most one job per building; broken jobs are dropped (their cost is not refunded: a corrupt job has no trustworthy price).
            var jobBuildings = new System.Collections.Generic.HashSet<string>();
            data.constructionQueue.RemoveAll(j => j == null || string.IsNullOrEmpty(j.buildingId) || j.targetLevel < 1 || !jobBuildings.Add(j.buildingId));
            foreach (Buildings.ConstructionJobData job in data.constructionQueue)
            {
                if (string.IsNullOrEmpty(job.jobId)) job.jobId = Guid.NewGuid().ToString("N");
                if (job.paid == null) job.paid = new System.Collections.Generic.List<ResourceAmount>();
            }

            SanitizeHeroes(data);
            SanitizeInventory(data);
            SanitizeEquipment(data);
            DroneService.Sanitize(data);

            if (data.lastLoginUtc < 0) data.lastLoginUtc = 0;
            if (data.lastSeenUtc < 0) data.lastSeenUtc = 0;
            if (data.lastFreeRecruitmentDay < 0) data.lastFreeRecruitmentDay = 0;
        }

        /// <summary>Heroes keep unknown ids (a hero may come back in a later version) but impossible numbers are clamped.</summary>
        private static void SanitizeHeroes(PlayerData data)
        {
            if (data.heroes == null) data.heroes = new System.Collections.Generic.List<Heroes.HeroInstanceData>();
            data.heroes.RemoveAll(h => h == null || string.IsNullOrEmpty(h.heroId));
            var seen = new System.Collections.Generic.HashSet<string>();
            data.heroes.RemoveAll(h => !seen.Add(h.heroId));
            foreach (Heroes.HeroInstanceData hero in data.heroes)
            {
                hero.level = Math.Max(1, Math.Min(Heroes.HeroRules.MaxLevel, hero.level));
                hero.stars = Math.Max(1, Math.Min(Heroes.HeroRules.MaxStars, hero.stars));
                hero.experience = Math.Max(0, Math.Min(Heroes.HeroRules.XpToNext(hero.level), hero.experience));
                hero.skills ??= new System.Collections.Generic.List<Heroes.HeroSkillProgress>();
                var abilities = new System.Collections.Generic.HashSet<string>();
                hero.skills.RemoveAll(skill => skill == null || string.IsNullOrEmpty(skill.abilityId) || !abilities.Add(skill.abilityId));
                foreach (Heroes.HeroSkillProgress skill in hero.skills)
                    skill.level = Math.Max(1, Math.Min(Heroes.HeroProgressionConfig.MaxSkillLevel, skill.level));
            }
        }

        /// <summary>Unknown item ids are kept (an item may come back in a later version); impossible amounts are repaired.</summary>
        private static void SanitizeInventory(PlayerData data)
        {
            if (data.inventory == null) data.inventory = new System.Collections.Generic.List<Inventory.InventoryItemData>();
            data.inventory.RemoveAll(i => i == null || string.IsNullOrEmpty(i.itemId));

            // Duplicate stacks of one item are merged instead of dropped, so no item is lost.
            var merged = new System.Collections.Generic.Dictionary<string, Inventory.InventoryItemData>();
            foreach (Inventory.InventoryItemData stack in data.inventory)
            {
                if (merged.TryGetValue(stack.itemId, out Inventory.InventoryItemData first))
                    first.amount = (int)Math.Min((long)int.MaxValue, (long)Math.Max(0, first.amount) + Math.Max(0, stack.amount));
                else
                {
                    stack.amount = Math.Max(0, stack.amount);
                    merged[stack.itemId] = stack;
                }
            }
            data.inventory.Clear();
            data.inventory.AddRange(merged.Values);
            data.inventory.RemoveAll(i => i.amount <= 0);
        }

        /// <summary>
        /// Broken pieces are dropped, a repeated instance id keeps only its first piece (so a piece can never exist twice), levels
        /// are clamped. Unknown definition ids are kept (the piece may come back in a later version).
        /// </summary>
        private static void SanitizeEquipment(PlayerData data)
        {
            if (data.equipment == null) data.equipment = new System.Collections.Generic.List<Equipment.EquipmentInstanceData>();
            data.equipment.RemoveAll(e => e == null || string.IsNullOrEmpty(e.instanceId) || string.IsNullOrEmpty(e.definitionId));
            var seen = new System.Collections.Generic.HashSet<string>();
            data.equipment.RemoveAll(e => !seen.Add(e.instanceId));
            foreach (Equipment.EquipmentInstanceData piece in data.equipment)
            {
                piece.level = Math.Max(1, Math.Min(Equipment.EquipmentConfig.AbsoluteMaxLevel, piece.level));
                if (string.IsNullOrEmpty(piece.equippedHeroId)) piece.equippedHeroId = null;
            }
        }
    }
}
