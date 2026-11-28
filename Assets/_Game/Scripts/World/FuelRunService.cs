using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Progress;
using Deadzone.SaveSystem;

namespace Deadzone.World
{
    /// <summary>The player's choice of vehicle for a fuel run (save-independent catalogue).</summary>
    public sealed class FuelVehicleDef
    {
        public string id;
        public string nameKey;
        public int garageLevel;       // Convoy Garage level needed
        public double speed;          // 1.0 = light vehicle
        public long capacity;         // fuel it can carry
        public double ambushKeep;     // share of the load kept when ambushed (armour)
    }

    public sealed class FuelRouteDef
    {
        public string id;
        public string nameKey;
        public long baseSeconds;      // round trip at speed 1.0
        public int baseRiskPercent;
        public double rewardMultiplier;
        public int scrap;
    }

    public static class FuelRunCatalog
    {
        public const string ScrapItem = "scrap_metal";
        public const string PartItem = "vehicle_part";
        public const int ScrapPerPart = 10;
        public const int SteelPerPart = 100;
        public const int MaxPartsPerVehicle = 5;
        public const long FuelPerDepotDifficulty = 1200;

        public static readonly FuelVehicleDef[] Vehicles =
        {
            new FuelVehicleDef { id = "jeep", nameKey = "fuelrun.vehicle.jeep", garageLevel = 1, speed = 1.0, capacity = 1800, ambushKeep = 0.30 },
            new FuelVehicleDef { id = "truck", nameKey = "fuelrun.vehicle.truck", garageLevel = 2, speed = 0.6, capacity = 5000, ambushKeep = 0.65 }
        };

        public static readonly FuelRouteDef[] Routes =
        {
            new FuelRouteDef { id = "safe", nameKey = "fuelrun.route.safe", baseSeconds = 1800, baseRiskPercent = 12, rewardMultiplier = 1.0, scrap = 2 },
            new FuelRouteDef { id = "risky", nameKey = "fuelrun.route.risky", baseSeconds = 720, baseRiskPercent = 45, rewardMultiplier = 1.6, scrap = 4 }
        };

        public static FuelVehicleDef Vehicle(string id) => Array.Find(Vehicles, v => v.id == id);
        public static FuelRouteDef Route(string id) => Array.Find(Routes, r => r.id == id);
    }

    public enum FuelRunBlockReason { None, RadarMissing, NoDepot, GarageMissing, VehicleLocked, UnknownRoute, UnknownVehicle, Busy }
    public enum FuelThreatOutcome { Pending = 0, Defended = 1, Lost = 2, Overrun = 3 }
    public enum FuelThreatBlockReason { None, NoThreat, NotArrived, AlreadyResolved, Blocked, CannotAfford, AlreadyReinforced }
    public enum WorkshopResult { Success, NotEnoughScrap, NotEnoughSteel, StorageFull, MaxParts, NoPart, UnknownVehicle }

    // ---------------------------------------------------------------------- save data (WorldProgressData.fuelRun, save version 15)

    [Serializable]
    public sealed class FuelRunData
    {
        public string runId;
        public string routeId;
        public string vehicleId;
        public int depotDifficulty;
        public long depotCycle;
        public long startUtc;
        public long endUtc;
        public int riskPercent;
        public bool ambushed;
        public long fuelReward;      // what will be delivered (already reduced when ambushed)
        public int scrapReward;
        public bool delivered;
    }

    [Serializable]
    public sealed class FuelThreatData
    {
        public string threatId;
        public int wave;
        public long warnUtc;
        public long arriveUtc;
        public long expireUtc;
        public bool reinforced;
        public int decision;         // 0 none, 1 keep producing, 2 reinforce, 3 heal
        public bool resolved;
        public int outcome;          // FuelThreatOutcome
        public string reportId;
    }

    [Serializable]
    public sealed class FuelRunResultData
    {
        public string runId;
        public string routeId;
        public string vehicleId;
        public bool ambushed;
        public long fuel;
        public int scrap;
        public bool seen;
    }

    [Serializable]
    public sealed class VehiclePartData
    {
        public string vehicleId;
        public int count;
    }

    [Serializable]
    public sealed class FuelRunProgressData
    {
        public bool hasRun;
        public FuelRunData run = new FuelRunData();
        public bool hasThreat;
        public FuelThreatData threat = new FuelThreatData();
        public bool hasResult;
        public FuelRunResultData result = new FuelRunResultData();
        public long lastDepotCycle = -1;
        public int runsDelivered;
        public int threatsDefended;
        public List<VehiclePartData> parts = new List<VehiclePartData>();
    }

    public struct FuelDepot
    {
        public long cycle;
        public int difficulty;
        public long pool;
        public bool available;
    }

    /// <summary>Everything the player sees before sending a convoy. The same numbers are used for the real launch.</summary>
    public struct FuelRunQuote
    {
        public FuelRunBlockReason block;
        public long seconds;
        public long capacity;
        public long fuelOnSuccess;
        public long fuelOnAmbush;
        public int scrapOnSuccess;
        public int riskPercent;
        public FuelDepot depot;
    }

    /// <summary>
    /// 05.08 / 02.11 / 04.3.4 / 02.12: the radar finds a fuel depot every hour; the player picks a route and a vehicle (Convoy Garage level),
    /// sees time, capacity, reward and zombie risk, and sends one convoy. The result is rolled at launch (stored) and paid exactly once when the convoy is home.
    /// An ambushed convoy brings a radar warning and one zombie wave to the base. Scrap from convoys becomes vehicle parts in the workshop.
    /// </summary>
    public sealed class FuelRunService
    {
        public const int WarningBaseSeconds = 300;
        public const int WarningPerRadarLevel = 180;
        public const int ResponseWindowSeconds = 900;
        public const int OverrunDamagePerWave = 40;

        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Func<int> garageLevel;
        private readonly Func<int> radarLevel;
        private readonly Func<ResearchEffect, double> research;
        private readonly BattleService battles;
        private readonly Func<string, int> itemCount;
        private readonly Func<string, int, bool> removeItem;
        private readonly Func<string, int, int> addItem;
        private readonly Action onChanged;

        public FuelRunService(PlayerData data, ResourceWallet wallet, IGameClock clock, Func<int> garageLevel, Func<int> radarLevel,
            Func<ResearchEffect, double> researchMultiplier, BattleService battles, Func<string, int> itemCount, Func<string, int, bool> removeItem,
            Func<string, int, int> addItem, Action onChanged)
        {
            this.data = data;
            this.wallet = wallet;
            this.clock = clock;
            this.garageLevel = garageLevel;
            this.radarLevel = radarLevel;
            this.research = researchMultiplier ?? (_ => 1.0);
            this.battles = battles;
            this.itemCount = itemCount;
            this.removeItem = removeItem;
            this.addItem = addItem;
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
            if (data.world.fuelRun == null) data.world.fuelRun = new FuelRunProgressData();
        }

        private bool mutationPending;
        public bool IsMutating { get; private set; }

        // Inventory, wallet and battle callbacks may request a save. Game.Save defers those while
        // this transaction is incomplete; the final callback writes only the settled state.
        private T Mutate<T>(Func<T> action, T busyResult)
        {
            if (IsMutating) return busyResult;
            IsMutating = true;
            mutationPending = true;
            try { return action(); }
            finally
            {
                IsMutating = false;
                if (mutationPending) { mutationPending = false; onChanged?.Invoke(); }
            }
        }

        private FuelRunProgressData State => data.world.fuelRun;
        public bool HasRun => State.hasRun;
        public FuelRunData Run => State.hasRun ? State.run : null;
        public bool HasThreat => State.hasThreat;
        public FuelThreatData Threat => State.hasThreat ? State.threat : null;
        public FuelRunResultData LastResult => State.hasResult ? State.result : null;
        public int GarageLevel => garageLevel();
        public int RadarLevel => radarLevel();
        public int RunsDelivered => State.runsDelivered;
        public long RunRemainingSeconds => State.hasRun ? Math.Max(0, State.run.endUtc - clock.UtcNowSeconds) : 0;

        // ------------------------------------------------------------------ depot (found by the radar)

        public FuelDepot CurrentDepot()
        {
            long cycle = clock.UtcNowSeconds / RadarService.RefreshSeconds;
            int level = radarLevel();
            int max = Math.Max(1, Math.Min(5, 1 + level / 2));
            int difficulty = level <= 0 ? 0 : 1 + (int)((cycle * 7 + level) % max);
            return new FuelDepot { cycle = cycle, difficulty = difficulty, pool = difficulty * FuelRunCatalog.FuelPerDepotDifficulty, available = level > 0 && State.lastDepotCycle != cycle };
        }

        public long SecondsToNextDepot => RadarService.RefreshSeconds - clock.UtcNowSeconds % RadarService.RefreshSeconds;

        // ------------------------------------------------------------------ vehicles and parts

        public int PartsInstalled(string vehicleId) => State.parts.Find(p => p.vehicleId == vehicleId)?.count ?? 0;
        public int PartsInStock => itemCount(FuelRunCatalog.PartItem);
        public int ScrapInStock => itemCount(FuelRunCatalog.ScrapItem);
        public bool IsUnlocked(FuelVehicleDef vehicle) => vehicle != null && garageLevel() >= vehicle.garageLevel;

        public double SpeedOf(FuelVehicleDef vehicle) => vehicle.speed * (1.0 + 0.05 * PartsInstalled(vehicle.id));
        public long CapacityOf(FuelVehicleDef vehicle) =>
            (long)(vehicle.capacity * (1.0 + 0.06 * PartsInstalled(vehicle.id)) * research(ResearchEffect.CarryCapacity));

        public int RiskPercent(FuelRouteDef route) =>
            Math.Max(5, Math.Min(90, route.baseRiskPercent - Math.Min(10, radarLevel() * 2)));

        // ------------------------------------------------------------------ quote and launch

        public FuelRunQuote Quote(string routeId, string vehicleId)
        {
            var quote = new FuelRunQuote { depot = CurrentDepot() };
            FuelRouteDef route = FuelRunCatalog.Route(routeId);
            FuelVehicleDef vehicle = FuelRunCatalog.Vehicle(vehicleId);
            if (route == null) { quote.block = FuelRunBlockReason.UnknownRoute; return quote; }
            if (vehicle == null) { quote.block = FuelRunBlockReason.UnknownVehicle; return quote; }

            quote.capacity = CapacityOf(vehicle);
            quote.riskPercent = RiskPercent(route);
            quote.seconds = Math.Max(60, (long)Math.Ceiling(route.baseSeconds / SpeedOf(vehicle) / research(ResearchEffect.MarchSpeed)));
            double load = Math.Min(quote.capacity, quote.depot.pool) * route.rewardMultiplier * research(ResearchEffect.RewardBonus);
            quote.fuelOnSuccess = (long)load;
            quote.fuelOnAmbush = (long)(load * vehicle.ambushKeep);
            quote.scrapOnSuccess = route.scrap + quote.depot.difficulty / 2;

            if (radarLevel() <= 0) quote.block = FuelRunBlockReason.RadarMissing;
            else if (garageLevel() <= 0) quote.block = FuelRunBlockReason.GarageMissing;
            else if (!IsUnlocked(vehicle)) quote.block = FuelRunBlockReason.VehicleLocked;
            else if (State.hasRun) quote.block = FuelRunBlockReason.Busy;
            else if (!quote.depot.available) quote.block = FuelRunBlockReason.NoDepot;
            return quote;
        }

        public FuelRunBlockReason Launch(string routeId, string vehicleId, out FuelRunData run)
        {
            run = null;
            FuelRunQuote quote = Quote(routeId, vehicleId);
            if (quote.block != FuelRunBlockReason.None) return quote.block;
            FuelRouteDef route = FuelRunCatalog.Route(routeId);
            FuelVehicleDef vehicle = FuelRunCatalog.Vehicle(vehicleId);

            long now = clock.UtcNowSeconds;
            int seed = unchecked((int)(quote.depot.cycle * 7919 + State.runsDelivered * 31 + StableHash(routeId) + StableHash(vehicleId) * 3));
            bool ambushed = Roll(seed) * 100.0 < quote.riskPercent;
            int scrap = ambushed ? Math.Max(1, quote.scrapOnSuccess / 2) : quote.scrapOnSuccess;

            State.lastDepotCycle = quote.depot.cycle; // the depot is taken BEFORE anything else changes
            State.run = new FuelRunData
            {
                runId = Guid.NewGuid().ToString("N"), routeId = route.id, vehicleId = vehicle.id, depotDifficulty = quote.depot.difficulty, depotCycle = quote.depot.cycle,
                startUtc = now, endUtc = now + quote.seconds, riskPercent = quote.riskPercent, ambushed = ambushed,
                fuelReward = ambushed ? quote.fuelOnAmbush : quote.fuelOnSuccess, scrapReward = scrap
            };
            State.hasRun = true;
            run = State.run;
            GameStats.Add(StatKeys.FuelRunsSent, 1);
            Changed();
            return FuelRunBlockReason.None;
        }

        // ------------------------------------------------------------------ time (also after loading a save)

        /// <summary>Delivers a finished convoy once and settles an expired threat. Returns true when anything changed.</summary>
        public bool Process()
        {
            long now = clock.UtcNowSeconds;
            bool due = State.hasRun && !State.run.delivered && State.run.endUtc <= now
                || State.hasThreat && !State.threat.resolved && State.threat.expireUtc <= now;
            return due && Mutate(ProcessInternal, false);
        }

        private bool ProcessInternal()
        {
            bool changed = false;
            long now = clock.UtcNowSeconds;
            if (State.hasRun && !State.run.delivered && State.run.endUtc <= now)
            {
                Deliver(State.run, now);
                changed = true;
            }
            if (State.hasThreat && !State.threat.resolved && State.threat.expireUtc <= now)
            {
                Overrun(State.threat);
                changed = true;
            }
            if (changed) Changed();
            return changed;
        }

        private void Deliver(FuelRunData run, long now)
        {
            run.delivered = true;   // record first: a second Process() or a reload cannot pay again
            State.hasRun = false;
            State.runsDelivered++;
            long fuel = run.fuelReward > 0 ? wallet.Add(ResourceType.Fuel, run.fuelReward) : 0;
            int scrap = run.scrapReward > 0 ? addItem(FuelRunCatalog.ScrapItem, run.scrapReward) : 0;
            State.result = new FuelRunResultData { runId = run.runId, routeId = run.routeId, vehicleId = run.vehicleId, ambushed = run.ambushed, fuel = fuel, scrap = scrap, seen = false };
            State.hasResult = true;
            GameStats.Add(StatKeys.FuelRunsDelivered, 1);
            if (run.ambushed) StartThreat(run, now);
        }

        // ------------------------------------------------------------------ 04.3.4: the radar warns, one wave comes

        public static int WaveFor(FuelRunData run) => run.depotDifficulty + (run.routeId == "risky" ? 2 : 1);

        /// <summary>Optional: Watchtower level (each level adds <see cref="WarningPerWatchtowerLevel"/> seconds of warning).</summary>
        public Func<int> WatchtowerLevel { get; set; }
        public const int WarningPerWatchtowerLevel = 120;

        public int WarningSeconds => WarningBaseSeconds + WarningPerRadarLevel * Math.Max(0, radarLevel()) + WarningPerWatchtowerLevel * Math.Max(0, WatchtowerLevel?.Invoke() ?? 0);

        private void StartThreat(FuelRunData run, long now)
        {
            if (State.hasThreat && !State.threat.resolved) return; // one wave at a time
            State.threat = new FuelThreatData
            {
                threatId = Guid.NewGuid().ToString("N"), wave = WaveFor(run), warnUtc = now, arriveUtc = now + WarningSeconds,
                expireUtc = now + WarningSeconds + ResponseWindowSeconds
            };
            State.hasThreat = true;
        }

        /// <summary>The wave the radar reports: same definition the Red Alert uses (offset waves).</summary>
        public static StageDefinition ThreatDefinition(FuelThreatData threat) => BattleService.WaveDefinition(threat.wave + RedAlertService.WaveOffset);

        public long SecondsToArrival => State.hasThreat ? Math.Max(0, State.threat.arriveUtc - clock.UtcNowSeconds) : 0;
        public long SecondsToExpiry => State.hasThreat ? Math.Max(0, State.threat.expireUtc - clock.UtcNowSeconds) : 0;
        public static long ReinforceSteelCost(int wave) => 150L * wave;

        public FuelThreatBlockReason SetDecision(int decision)
        {
            if (!State.hasThreat) return FuelThreatBlockReason.NoThreat;
            if (State.threat.resolved) return FuelThreatBlockReason.AlreadyResolved;
            State.threat.decision = Math.Max(0, Math.Min(3, decision));
            Changed();
            return FuelThreatBlockReason.None;
        }

        public FuelThreatBlockReason Reinforce()
        {
            if (!State.hasThreat) return FuelThreatBlockReason.NoThreat;
            if (State.threat.resolved) return FuelThreatBlockReason.AlreadyResolved;
            if (State.threat.reinforced) return FuelThreatBlockReason.AlreadyReinforced;
            if (!wallet.TrySpend(ResourceType.Steel, ReinforceSteelCost(State.threat.wave))) return FuelThreatBlockReason.CannotAfford;
            State.threat.reinforced = true;
            State.threat.decision = 2;
            Changed();
            return FuelThreatBlockReason.None;
        }

        public FuelThreatBlockReason Defend(out BattleReportData report)
        {
            report = null;
            if (!State.hasThreat) return FuelThreatBlockReason.NoThreat;
            FuelThreatData threat = State.threat;
            if (threat.resolved) return FuelThreatBlockReason.AlreadyResolved;
            if (clock.UtcNowSeconds < threat.arriveUtc) return FuelThreatBlockReason.NotArrived;

            List<CombatGroup> zombies = StageCatalog.BuildZombies(ThreatDefinition(threat));
            List<CombatGroup> extra = null;
            if (threat.reinforced)
                extra = new List<CombatGroup> { CombatGroup.FromStructure("convoy_barricade", "combat.barricade", 1, 60, 600 + 300.0 * threat.wave, CombatRow.Front) };
            BattleBlockReason reason = battles.FightCustom("convoy:" + threat.wave, 0, 7500 + threat.wave, zombies, RedAlertService.WaveRewards(threat.wave), out report, true, extra);
            if (reason != BattleBlockReason.None) return FuelThreatBlockReason.Blocked;

            threat.resolved = true; // the wave is settled once, whatever the result
            threat.reportId = report.reportId;
            if (report.victory)
            {
                threat.outcome = (int)FuelThreatOutcome.Defended;
                State.threatsDefended++;
                GameStats.Add(StatKeys.RedAlertWaves, 1);
                GameStats.Add(StatKeys.FuelThreatsDefended, 1);
            }
            else
            {
                threat.outcome = (int)FuelThreatOutcome.Lost;
                long survivors = 0;
                foreach (BattleReportLine line in report.lines)
                    if (line.side == CombatSide.Zombie) survivors += Math.Max(0, line.initial - line.lost);
                DamageBase(survivors * 10);
            }
            Changed();
            return FuelThreatBlockReason.None;
        }

        private void Overrun(FuelThreatData threat)
        {
            threat.resolved = true;
            threat.outcome = (int)FuelThreatOutcome.Overrun;
            DamageBase(OverrunDamagePerWave * threat.wave);
        }

        private void DamageBase(long amount)
        {
            long current = battles.BaseHealth;
            data.combat.baseHealth = Math.Max(0, current - Math.Max(0, amount));
        }

        // ------------------------------------------------------------------ 02.12: scrap workshop

        public bool CanCraftPart() => itemCount(FuelRunCatalog.ScrapItem) >= FuelRunCatalog.ScrapPerPart && wallet.Get(ResourceType.Steel) >= FuelRunCatalog.SteelPerPart;

        /// <summary>Scrap + steel become one vehicle part. All-or-nothing: nothing is lost when a step fails.</summary>
        public WorkshopResult CraftPart() => Mutate(CraftPartInternal, WorkshopResult.NotEnoughScrap);

        private WorkshopResult CraftPartInternal()
        {
            if (itemCount(FuelRunCatalog.ScrapItem) < FuelRunCatalog.ScrapPerPart) return WorkshopResult.NotEnoughScrap;
            if (wallet.Get(ResourceType.Steel) < FuelRunCatalog.SteelPerPart) return WorkshopResult.NotEnoughSteel;
            if (!removeItem(FuelRunCatalog.ScrapItem, FuelRunCatalog.ScrapPerPart)) return WorkshopResult.NotEnoughScrap;
            if (!wallet.TrySpend(ResourceType.Steel, FuelRunCatalog.SteelPerPart))
            {
                addItem(FuelRunCatalog.ScrapItem, FuelRunCatalog.ScrapPerPart); // give the scrap back
                return WorkshopResult.NotEnoughSteel;
            }
            if (addItem(FuelRunCatalog.PartItem, 1) < 1)
            {
                addItem(FuelRunCatalog.ScrapItem, FuelRunCatalog.ScrapPerPart);
                wallet.Add(ResourceType.Steel, FuelRunCatalog.SteelPerPart);
                return WorkshopResult.StorageFull;
            }
            GameStats.Add(StatKeys.VehiclePartsCrafted, 1);
            Changed();
            return WorkshopResult.Success;
        }

        public WorkshopResult InstallPart(string vehicleId)
        {
            if (FuelRunCatalog.Vehicle(vehicleId) == null) return WorkshopResult.UnknownVehicle;
            if (PartsInstalled(vehicleId) >= FuelRunCatalog.MaxPartsPerVehicle) return WorkshopResult.MaxParts;
            if (!removeItem(FuelRunCatalog.PartItem, 1)) return WorkshopResult.NoPart;
            VehiclePartData entry = State.parts.Find(p => p.vehicleId == vehicleId);
            if (entry == null) State.parts.Add(entry = new VehiclePartData { vehicleId = vehicleId });
            entry.count++;
            Changed();
            return WorkshopResult.Success;
        }

        public void MarkResultSeen()
        {
            if (State.hasResult && !State.result.seen) { State.result.seen = true; Changed(); }
        }

        private void Changed() => onChanged?.Invoke();

        /// <summary>Integer hash to [0,1): neighbouring seeds give unrelated rolls (System.Random does not), identical on every device.</summary>
        private static double Roll(int seed)
        {
            uint x = unchecked((uint)seed);
            x ^= x >> 16; x = unchecked(x * 0x7feb352dU);
            x ^= x >> 15; x = unchecked(x * 0x846ca68bU);
            x ^= x >> 16;
            return x / 4294967296.0;
        }

        /// <summary>Stable across runtimes (string.GetHashCode is not): the roll must replay the same on every device.</summary>
        private static int StableHash(string text)
        {
            int h = 17;
            foreach (char c in text) h = unchecked(h * 31 + c);
            return Math.Abs(h % 1000);
        }
    }
}
