using Deadzone.Net;
using System;
using System.Collections.Generic;
using System.Globalization;
using Deadzone.Alliance;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.Progress;
using Deadzone.Season;
using Deadzone.Shop;
using Deadzone.Troops;
using Deadzone.World;
using Deadzone.Drones;

namespace Deadzone.SaveSystem
{
    [Serializable]
    public sealed class ResourceAmount
    {
        public ResourceType type;
        public long amount;
    }

    /// <summary>All persistent per-player state. Plain data only (JsonUtility friendly).</summary>
    [Serializable]
    public sealed class PlayerData
    {
        public string playerId;
        /// <summary>NET.01/03: linked account provider and selected game server (empty in old saves).</summary>
        public string accountProvider = "";
        public long accountLinkedUtc;
        public string selectedServerId = "";
        /// <summary>NET.04 local social graph (friends, blocks, private messages).</summary>
        public SocialSaveData social = new SocialSaveData();
        public string playerName;
        public Language language;
        public int commanderLevel = 1;
        public long commanderExperience;
        public int vipLevel;
        public long combatPower;
        public List<ResourceAmount> resources = new List<ResourceAmount>();
        public string createdUtc;
        public string lastSavedUtc;

        // ---- Save version 2 (all timestamps are UTC unix seconds)
        public List<BuildingInstanceData> buildings = new List<BuildingInstanceData>();
        public List<ConstructionJobData> constructionQueue = new List<ConstructionJobData>();
        public long lastLoginUtc;
        /// <summary>Highest clock value ever observed; protects against setting the device clock backwards.</summary>
        public long lastSeenUtc;

        // ---- Save version 3
        public List<HeroInstanceData> heroes = new List<HeroInstanceData>();
        /// <summary>PHASE 03.2: item stacks and the one-time flag for the starting test items.</summary>
        public List<InventoryItemData> inventory = new List<InventoryItemData>();
        public bool starterItemsReceived;

        // ---- Save version 5 (PHASE 03.3)
        public List<EquipmentInstanceData> equipment = new List<EquipmentInstanceData>();
        public bool starterEquipmentReceived;

        // ---- Save version 6 (PHASE 03.4)
        public long lastFreeRecruitmentDay;

        // ---- Save version 7 (PHASE 04.1)
        public List<TroopStackData> troops = new List<TroopStackData>();
        public List<TrainingJobData> trainingQueue = new List<TrainingJobData>();

        // ---- Save version 8 (PHASE 04.2-04.4)
        public SquadData squad = new SquadData();
        public List<TroopStackData> injured = new List<TroopStackData>();
        public List<HealingJobData> healingQueue = new List<HealingJobData>();
        public List<BattleReportData> battleReports = new List<BattleReportData>();
        public CombatProgressData combat = new CombatProgressData();

        // ---- Save version 9 (PHASE 05)
        public WorldProgressData world = new WorldProgressData();

        // ---- Save version 10 (PHASE 06)
        public ProgressSaveData progress = new ProgressSaveData();

        // ---- Save version 11 (PHASE 07)
        public ShopSaveData shop = new ShopSaveData();

        // ---- Save version 12 (PHASE 08, offline simulation)
        public AllianceSaveData alliance = new AllianceSaveData();

        // ---- Save version 13 (PHASE 08.5, offline simulation)
        public TerritorySaveData territory = new TerritorySaveData();

        // ---- Save version 14 (PHASE 11, offline simulation)
        public SeasonSaveData season = new SeasonSaveData();

        public List<DroneSlotData> drones = new List<DroneSlotData>();

        public static PlayerData CreateNew(GameConfig config) => CreateNew(config, DateTimeOffset.UtcNow.ToUnixTimeSeconds());

        /// <summary>'nowUtc' comes from the game clock so a new save and the production anchors share one time source.</summary>
        public static PlayerData CreateNew(GameConfig config, long nowUtc)
        {
            var data = new PlayerData
            {
                playerId = Guid.NewGuid().ToString("N"),
                playerName = config.defaultPlayerName,
                language = config.defaultLanguage,
                createdUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
            };

            foreach (GameConfig.StartingResource start in config.startingResources)
            {
                data.resources.Add(new ResourceAmount { type = start.type, amount = Math.Max(0, start.amount) });
            }

            AddStartingBuildings(data, config.startingBuildings, nowUtc);
            DroneService.EnsureDroneData(data);
            data.lastLoginUtc = nowUtc;
            data.lastSeenUtc = nowUtc;
            return data;
        }

        /// <summary>Adds missing starting buildings at their start level. Existing instances are never touched.</summary>
        public static void AddStartingBuildings(PlayerData data, IEnumerable<GameConfig.StartingBuilding> starting, long nowUtc)
        {
            foreach (GameConfig.StartingBuilding start in starting)
            {
                if (string.IsNullOrEmpty(start.buildingId)) continue;
                if (data.buildings.Exists(b => b.buildingId == start.buildingId)) continue;
                data.buildings.Add(new BuildingInstanceData
                {
                    instanceId = start.buildingId,
                    buildingId = start.buildingId,
                    level = Math.Max(1, start.level),
                    productionAnchorUtc = nowUtc,
                    lastCollectedUtc = nowUtc
                });
            }
        }
    }
}
