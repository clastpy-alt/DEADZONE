using System;
using System.Collections.Generic;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Alliance;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Season;
using Deadzone.Shop;
using Deadzone.Troops;
using Deadzone.Drones;
using Deadzone.World;
using UnityEngine;

namespace Deadzone.Core
{
    /// <summary>
    /// Thin service holder: config, player data, wallet, save and game state.
    /// No gameplay logic lives here. EnsureInitialized() is safe to call from any scene,
    /// so pressing Play directly in the Base scene works.
    /// </summary>
    public static class Game
    {
        public static bool IsInitialized { get; private set; }
        public static GameConfig Config { get; private set; }
        public static SaveService Saves { get; private set; }
        public static PlayerData Player { get; private set; }
        public static ResourceWallet Wallet { get; private set; }
        public static BuildingDatabase BuildingDb { get; private set; }
        public static BuildingManager Buildings { get; private set; }
        public static BuildingUpgradeService Upgrades { get; private set; }
        public static HeroDatabase HeroDb { get; private set; }
        public static HeroManager Heroes { get; private set; }
        public static HeroProgressionService HeroProgression { get; private set; }
        private static HeroProgressionConfig heroProgressionConfig;
        public static ItemDatabase ItemDb { get; private set; }
        public static InventoryService Inventory { get; private set; }
        public static EquipmentDatabase EquipDb { get; private set; }
        public static EquipmentService Equipment { get; private set; }
        public static TroopService Troops { get; private set; }
        public static DroneService Drones { get; private set; }
        public static SquadService Squad { get; private set; }
        public static HospitalService Hospital { get; private set; }
        public static BattleService Battles { get; private set; }
        public static ResearchService Research { get; private set; }
        public static MarchService Marches { get; private set; }
        public static WorldShieldService Shield { get; private set; }
        public static WorldScoutService Scouts { get; private set; }
        public static WorldRelocationService Relocation { get; private set; }
        public static RadarService Radar { get; private set; }
        public static FuelRunService FuelRuns { get; private set; }
        public static ProgressTracker Progress { get; private set; }
        public static QuestService Quests { get; private set; }
        public static DailyRewardService Daily { get; private set; }
        public static EventService Events { get; private set; }
        public static ProfileService Profile { get; private set; }
        public static ArmsRaceService ArmsRace { get; private set; }
        public static MailService Mail { get; private set; }
        public static NotificationService Notifications { get; private set; }
        public static GuideService Guide { get; private set; }
        public static AnalyticsService Analytics { get; private set; }
        public static AllianceService Alliance { get; private set; }
        public static TerritoryService Territory { get; private set; }
        public static SeasonalService Season { get; private set; }
        public static RedAlertService RedAlert { get; private set; }
        public static VipService Vip { get; private set; }
        public static PurchaseService Purchases { get; private set; }
        public static BattlePassService Pass { get; private set; }
        public static MockPurchaseProvider MockStore { get; private set; }
        /// <summary>Time source for production and construction. Replace with a server clock for multiplayer.</summary>
        public static IGameClock Clock { get; set; } = new SystemGameClock();
        public static GameState State { get; private set; } = GameState.Booting;
        public static SaveService.LoadOutcome LastLoadOutcome { get; private set; }

        /// <summary>Tests and tools can redirect the save folder (never set in a shipping flow). Null = Application.persistentDataPath/saves.</summary>
        public static string SaveDirectoryOverride { get; set; }
        /// <summary>How many constructions finished while the game was closed (set during start-up, for diagnostics and the welcome-back toast).</summary>
        public static int LastOfflineCompletionCount { get; private set; }

        private static readonly System.Collections.Generic.List<KeyValuePair<string, int>> OfflineCompletions = new System.Collections.Generic.List<KeyValuePair<string, int>>();

        /// <summary>Returns the constructions that finished while the game was closed and forgets them (called once by the HUD).</summary>
        public static System.Collections.Generic.List<KeyValuePair<string, int>> ConsumeOfflineCompletions()
        {
            var copy = new System.Collections.Generic.List<KeyValuePair<string, int>>(OfflineCompletions);
            OfflineCompletions.Clear();
            return copy;
        }

        /// <summary>Test hook: forgets all runtime state so the next EnsureInitialized() loads from 'saveDirectory' with 'clock'.</summary>
        public static void ResetForTests(string saveDirectory, IGameClock clock)
        {
            ResetStatics();
            SaveDirectoryOverride = saveDirectory;
            if (clock != null) Clock = clock;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsInitialized = false;
            Config = null;
            Saves = null;
            Player = null;
            Wallet = null;
            BuildingDb = null;
            Buildings = null;
            Upgrades = null;
            HeroDb = null;
            Heroes = null;
            HeroProgression = null;
            heroProgressionConfig = null;
            ItemDb = null;
            Inventory = null;
            EquipDb = null;
            Equipment = null;
            Troops = null;
            Drones = null;
            Squad = null;
            Hospital = null;
            Battles = null;
            Research = null;
            Marches = null;
            Shield = null;
            Scouts = null;
            Relocation = null;
            Radar = null;
            FuelRuns = null;
            Progress?.Dispose();
            Progress = null;
            Quests = null;
            Daily = null;
            Events = null;
            Profile = null;
            ArmsRace = null;
            Mail = null;
            Notifications = null;
            Guide = null;
            Analytics = null;
            Alliance = null;
            Territory = null;
            Season = null;
            RedAlert = null;
            Vip?.Dispose();
            Vip = null;
            Purchases = null;
            Pass = null;
            MockStore = null;
            GameStats.ClearAll();
            Clock = new SystemGameClock();
            State = GameState.Booting;
            PlayerPower.ClearSources();
            GameEvents.ClearAll();
            SaveDirectoryOverride = null;
            LastOfflineCompletionCount = 0;
            OfflineCompletions.Clear();
        }

        public static void EnsureInitialized()
        {
            if (IsInitialized) return;

            Config = GameConfig.Load();
            BuildingDb = BuildingDatabase.Load();
            HeroDb = HeroDatabase.Load();
            heroProgressionConfig = HeroProgressionConfig.Load();
            ItemDb = ItemDatabase.Load();
            EquipDb = EquipmentDatabase.Load();
            Application.targetFrameRate = Config.targetFrameRate;

            Saves = new SaveService(string.IsNullOrEmpty(SaveDirectoryOverride) ? Path.Combine(Application.persistentDataPath, "saves") : SaveDirectoryOverride) { Clock = Clock };
            SaveService.LoadResult result = Saves.Load(Config);
            LastLoadOutcome = result.Outcome;
            Bind(result.Data);
            Loc.RestorePack();

            // Buildings that became part of the starting base after this save was created are added once (existing ones are never touched).
            PlayerData.AddStartingBuildings(Player, Config.startingBuildings, Buildings.Now());
            HeroManager.AddStartingHeroes(Player, HeroDb);
            InventoryService.AddStarterItems(Player, ItemDb);
            EquipmentService.AddStarterEquipment(Player, EquipDb);

            // Offline catch-up: finish constructions and credit capped production exactly once, then record the login.
            // The HUD does not exist yet, so the completions are remembered and shown by the HUD when it starts.
            OfflineCompletions.Clear();
            void Remember(string buildingId, int level) => OfflineCompletions.Add(new KeyValuePair<string, int>(buildingId, level));
            GameEvents.ConstructionCompleted += Remember;
            Troops.CompleteFinished();
            Hospital.CompleteFinished();
            Research.CompleteFinished();
            Marches.Process();
            FuelRuns.Process();
            try { LastOfflineCompletionCount = Upgrades.CompleteFinished(); }
            finally { GameEvents.ConstructionCompleted -= Remember; }
            Buildings.AccrueAll();
            Buildings.RecalculatePower();
            Analytics.StartSession();
            Guide.RegisterSession(Player.lastLoginUtc);
            Daily.RegisterLogin(Player.lastLoginUtc);
            Guide.EnsureStarted();
            Quests.Refresh();
            Profile.Refresh();
            Pass.EnsureSeason();
            Player.lastLoginUtc = Buildings.Now();

            if (result.Outcome != SaveService.LoadOutcome.Loaded)
            {
                Debug.Log($"[Game] Save load outcome: {result.Outcome}");
                Save(false);
            }

            IsInitialized = true;
            GameRuntime.EnsureExists();
        }

        public static void Save(bool manual)
        {
            if (Saves == null || Player == null || (FuelRuns != null && FuelRuns.IsMutating)) return;
            try
            {
                Saves.Save(Player);
                GameEvents.RaiseGameSaved(manual);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Game] Save failed: {ex}");
            }
        }

        /// <summary>Called by GameRuntime a few times per second and when the app resumes.</summary>
        public static void Tick()
        {
            if (!IsInitialized) return;
            Upgrades.CompleteFinished();
            Troops.CompleteFinished();
            Hospital.CompleteFinished();
            Research.CompleteFinished();
            Marches.Process();
            FuelRuns.Process();
            Pass.EnsureSeason();
            Events.Observe();
            ArmsRace.Observe();
            Mail.Sync();
            Guide.Refresh();
            Guide.TickTips();
            Analytics.Tick(() => Events.GetInstances());
            Alliance.Process();
            Territory.Process();
            Season.Process();
            Quests.Refresh();
            Profile.Refresh();
            Buildings.AccrueAll();
        }

        /// <summary>What the guide may ask the running game (tips and the welcome-back summary). Read-only questions, no side effects.</summary>
        private static GuideContext BuildGuideContext() => new GuideContext
        {
            ConstructionIdle = () => Player.constructionQueue.Count == 0,
            ResearchIdle = () => !Player.world.hasResearchJob,
            StorageNearlyFull = () =>
            {
                foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
                {
                    if (type == ResourceType.Gold) continue;
                    long capacity = Wallet.GetCapacity(type);
                    if (capacity > 0 && Wallet.Get(type) * 100 >= capacity * 95) return true;
                }
                return false;
            },
            RewardsWaiting = () => Quests.ClaimableCount() > 0 || Events.ClaimableCount() > 0 || Daily.CanClaimLogin || Daily.CanClaimChest,
            InjuredWaiting = () => Player.healingQueue.Count == 0 && Player.injured.Exists(s => s.count > 0),
            MarchSlotFree = () => Player.world.marches.Count < Marches.MaxMarches && Player.troops.Exists(s => s.count > 0),
            ReturnPackReady = () => Daily.CanClaimReturn,
            RunningEvents = () => Events.GetInstances().FindAll(e => e.status == EventStatus.Active).Count,
            UnreadMail = () => Mail.UnreadCount
        };

        public static void StartNewGame()
        {
            EnsureInitialized();
            Saves.DeleteAll();
            Bind(PlayerData.CreateNew(Config, Clock.UtcNowSeconds));
            Daily.RegisterLogin(0);
            Analytics.StartSession();
            Guide.EnsureStarted();
            Save(false);

            Buildings.RecalculatePower();
            GameEvents.RaisePlayerProfileChanged();
            GameEvents.RaiseConstructionChanged();
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                GameEvents.RaiseResourceChanged(type, Wallet.Get(type));
            }
        }

        public static void SetLanguage(Language language)
        {
            EnsureInitialized();
            Player.language = language;
            if (Loc.ActivePack != null) Loc.SetPack(null); // a built-in language replaces any extra language pack
            Loc.SetLanguage(language);
            Save(false);
        }

        public static void SetState(GameState state)
        {
            if (State == state) return;
            GameState old = State;
            State = state;
            GameEvents.RaiseGameStateChanged(old, state);
        }

        private static void Bind(PlayerData data)
        {
            if (Wallet != null) Wallet.Changed -= GameEvents.RaiseResourceChanged;

            Player = data;
            Wallet = new ResourceWallet(Player, type => (long)(Config.GetCapacity(type) * StorageFactor(type)) + (Buildings != null ? Buildings.GetCapacityBonus(type) : 0));
            Wallet.Changed += GameEvents.RaiseResourceChanged;
            Buildings = new BuildingManager(Player, BuildingDb, Wallet, Clock, Config);
            Upgrades = new BuildingUpgradeService(Player, Buildings, Wallet, Config, () => Save(false));

            if (Heroes != null) PlayerPower.Unregister(Heroes);
            void SaveHeroChange() { Buildings.RecalculatePower(); Save(false); }
            Heroes = new HeroManager(Player, HeroDb, Wallet, SaveHeroChange) { ProgressionConfig = heroProgressionConfig, HeadquartersLevel = () => TrainingBuildingLevel(BuildingType.Headquarters) };
            HeroManager.AddStartingHeroes(Player, HeroDb);
            PlayerPower.Register(Heroes);
            Inventory = new InventoryService(Player, ItemDb, Wallet, Heroes, Upgrades, () => Save(false));
            HeroProgression = new HeroProgressionService(Player, Heroes, Inventory, Wallet, Clock, heroProgressionConfig, SaveHeroChange);
            // Inventory speedups wire after the services they target are created:
            InventoryService.AddStarterItems(Player, ItemDb);
            EquipmentService.AddStarterEquipment(Player, EquipDb);
            Equipment = new EquipmentService(Player, EquipDb, Heroes, Wallet, () => { Buildings.RecalculatePower(); Save(false); });
            Heroes.Equipment = Equipment;
            if (Troops != null) PlayerPower.Unregister(Troops);
            Troops = new TroopService(Player, Wallet, Clock, TrainingBuildingLevel, Config.cancelRefundPercent, Config.instantFinishGoldPerMinute,
                () => { Buildings.RecalculatePower(); Save(false); });
            PlayerPower.Register(Troops);
            void SaveCombatChange() { Buildings.RecalculatePower(); Save(false); }
            if (Drones != null) PlayerPower.Unregister(Drones);
            Drones = new DroneService(Player, Wallet, () => TrainingBuildingLevel(BuildingType.DroneBase), SaveCombatChange);
            PlayerPower.Register(Drones);
            Squad = new SquadService(Player, Heroes, Troops, SaveCombatChange)
            {
                BuildDroneGroups = () => DroneCombatRules.BuildCombatGroups(Player, TrainingBuildingLevel(BuildingType.DroneBase))
            };
            Hospital = new HospitalService(Player, Troops, Wallet, Clock, () => TrainingBuildingLevel(BuildingType.MilitaryHospital),
                Config.cancelRefundPercent, Config.instantFinishGoldPerMinute, SaveCombatChange);
            Battles = new BattleService(Player, Squad, Troops, Hospital, Heroes, Wallet, Clock, TrainingBuildingLevel, SaveCombatChange);
            if (Research != null) PlayerPower.Unregister(Research);
            Research = new ResearchService(Player, Wallet, Clock, () => TrainingBuildingLevel(BuildingType.ResearchLaboratory),
                Config.cancelRefundPercent, Config.instantFinishGoldPerMinute, SaveCombatChange)
            { ExtraSlots = () => Vip != null && Vip.Level >= 10 ? 1 : 0 }; // 2026-12-01 spec: VIP 10 opens a second slot
            PlayerPower.Register(Research);
            Squad.Research = Boost;
            Squad.HeadquartersLevel = () => TrainingBuildingLevel(BuildingType.Headquarters);
            Buildings.ProductionMultiplier = () => Boost(ResearchEffect.ProductionSpeed);
            Troops.ResearchLevel = Research.GetLevel;
            Troops.TrainingSpeed = () => Boost(ResearchEffect.TrainingSpeed);
            Hospital.HealingSpeed = () => Boost(ResearchEffect.HealingSpeed);
            Battles.RewardMultiplier = () => Boost(ResearchEffect.RewardBonus);
            Marches = new MarchService(Player, Troops, Hospital, Wallet, Clock, () => 1 + TrainingBuildingLevel(BuildingType.Headquarters) / 5 + Vip.ExtraMarches,
                effect => Boost(effect) * (effect == ResearchEffect.GatherSpeed ? Vip.GatherSpeedMultiplier : 1.0), SaveCombatChange)
            { HeadquartersLevel = () => TrainingBuildingLevel(BuildingType.Headquarters), Inventory = Inventory };
            Shield = new WorldShieldService(Player, Clock, () => Save(false));
            Scouts = new WorldScoutService(Player, Clock, () => Save(false));
            Relocation = new WorldRelocationService(Player, Clock, () => Save(false));
            Progress?.Dispose();
            Progress = new ProgressTracker(Player, Wallet, () => Save(false));
            Vip?.Dispose();
            Vip = new VipService(Player, Progress, () => Clock.UtcNowSeconds, () => Save(false));
            Upgrades.DurationMultiplier = () => Vip.ConstructionTimeMultiplier / Math.Max(0.1, Boost(ResearchEffect.ConstructionSpeed));
            Inventory.Research = Research;
            Inventory.Troops = Troops;
            Quests = new QuestService(Player, Progress, () => Clock.UtcNowSeconds, () => Save(false)) { Inventory = Inventory };
            Daily = new DailyRewardService(Player, Progress, () => Clock.UtcNowSeconds, () => Save(false));
            Events = new EventService(Player, Progress, EventCatalog.Load(), () => Clock.UtcNowSeconds, () => Save(false)) { PointMultiplier = () => Boost(ResearchEffect.EventPoints) };
            Profile = new ProfileService(Player, Progress, () => PlayerPower.Calculate(Player, BuildingDb), EquipmentPower, () => Save(false));
            Radar = new RadarService(Player, Battles, Wallet, Clock, () => TrainingBuildingLevel(BuildingType.RadarStation), Boost, SaveCombatChange);
            FuelRuns = new FuelRunService(Player, Wallet, Clock, () => TrainingBuildingLevel(BuildingType.ConvoyGarage), () => TrainingBuildingLevel(BuildingType.RadarStation), Boost, Battles,
                Inventory.Count, Inventory.TryRemove, Inventory.Add, SaveCombatChange) { WatchtowerLevel = () => TrainingBuildingLevel(BuildingType.Watchtower) };
            ArmsRace = new ArmsRaceService(Player, Progress, ArmsRaceDef.Load(), () => Clock.UtcNowSeconds, () => Save(false)) { PointMultiplier = () => Boost(ResearchEffect.EventPoints) };
            RedAlert = new RedAlertService(Player, Battles, Events, () => Clock.UtcNowSeconds, () => Save(false));
            LiveOpsDef liveOps = LiveOpsDef.Current;
            Mail = new MailService(Player, Progress, () => Clock.UtcNowSeconds, () => Save(false)) { EventSource = () => Events.GetInstances(), LiveOps = liveOps };
            Notifications = new NotificationService(Player, () => Clock.UtcNowSeconds, utc => LocaleFormat.LocalOffsetMinutes(utc), new NullNotificationScheduler(), () => Events.GetInstances(), () => Save(false));
            Guide = new GuideService(Player, Progress, () => Clock.UtcNowSeconds, () => Save(false)) { Context = BuildGuideContext() };
            Analytics = new AnalyticsService(Player, Progress, () => Clock.UtcNowSeconds, () => Save(false))
            {
                Sink = new JsonlFileSink(Path.Combine(string.IsNullOrEmpty(SaveDirectoryOverride) ? Application.persistentDataPath : SaveDirectoryOverride, "analytics", "events.jsonl"))
            };
            Guide.Report = (name, detail) => Analytics.Track(name, detail);
            Analytics.Granted = () => { if (Guide.State == TutorialState.Active && Guide.StepIndex == 0) Analytics.Track("tutorial_started"); };
            var allianceContext = new AllianceContext
            {
                data = Player, wallet = Wallet, tracker = Progress, now = () => Clock.UtcNowSeconds, onChanged = SaveCombatChange, battles = Battles,
                addItem = (id, n) => Inventory.Add(id, n), troopCount = Troops.GetCount, changeTroops = Troops.AddTroops,
                injure = Hospital.ReceiveCasualties, research = Boost,
                applyAid = (kind, target, seconds) => kind == 0 ? Upgrades.ApplySpeedup(target, seconds) : Research.ApplySpeedup(seconds),
                hasJob = (kind, target) => kind == 0 ? Upgrades.GetJob(target) != null : Research.HasJob && Research.Job.techId == target
            };
            Alliance = new AllianceService(allianceContext);
            Territory = new TerritoryService(Alliance, allianceContext);
            Season = new SeasonalService(allianceContext) { GrantCosmetic = id => Profile.UnlockFrame(id) };
            Pass = new BattlePassService(Player, Progress, () => Clock.UtcNowSeconds, () => Save(false));
            MockStore = new MockPurchaseProvider();
            Purchases = new PurchaseService(Player, Wallet, Progress, () => Clock.UtcNowSeconds, MockStore, () => Save(false))
            {
                AddItem = (itemId, amount) => Inventory.Add(itemId, amount),
                GrantCosmetic = id => Profile.UnlockFrame(id),
                UnlockPremiumPass = Pass.UnlockPremium
            };
            Loc.SetLanguage(Player.language);
        }

        /// <summary>Research storage bonus applies to the base capacity of the bulk materials only.</summary>
        private static double StorageFactor(ResourceType type) =>
            Research != null && (type == ResourceType.Food || type == ResourceType.Wood || type == ResourceType.Steel || type == ResourceType.Fuel) ? Boost(ResearchEffect.StorageCapacity) : 1.0;

        /// <summary>Research bonus times the alliance technology bonus: what every game system reads.</summary>
        private static double Boost(ResearchEffect effect) => Research.Multiplier(effect) * (Alliance != null ? Alliance.Multiplier(effect) : 1.0);

        private static long EquipmentPower()
        {
            long total = 0;
            foreach (HeroInstanceData hero in Heroes.Owned) total += Equipment.GetBonusPower(hero.heroId);
            return total;
        }

        private static int TrainingBuildingLevel(BuildingType type)
        {
            int best = 0;
            foreach (BuildingInstanceData instance in Buildings.Instances)
            {
                BuildingDefinition definition = Buildings.GetDefinition(instance.buildingId);
                if (definition != null && definition.type == type && instance.level > best) best = instance.level;
            }
            return best;
        }
    }
}
