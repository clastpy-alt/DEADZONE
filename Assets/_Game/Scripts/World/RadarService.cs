using System;
using Deadzone.Progress;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;
using Deadzone.Buildings;

namespace Deadzone.World
{
    /// <summary>Explicit values: stored in saves, never renumber.</summary>
    public enum RadarMissionKind
    {
        ZombieHunt = 0, RescueSurvivors = 1, HospitalExploration = 2, LaboratoryExploration = 3, ResourceGathering = 4, MutantHunt = 5, EquipmentRecovery = 6
    }

    public enum RadarBlockReason { None, RadarMissing, UnknownMission, AlreadyDone, NotEnoughEnergy, EmptySquad, RefreshNotReady }

    /// <summary>
    /// Radar missions: the radar level decides how many missions exist and how hard they can be. Every mission is a squad fight with
    /// a kind-specific enemy and reward table; energy is the cost. The list refreshes hourly or on demand for energy.
    /// </summary>
    public sealed class RadarService
    {
        public const int RefreshSeconds = 3600;
        public const int RefreshEnergyCost = 10;

        private readonly PlayerData data;
        private readonly BattleService battles;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Func<int> radarLevel;
        private readonly Func<ResearchEffect, double> research;
        private readonly Action onChanged;

        private readonly RadarTables tables;

        public RadarService(PlayerData data, BattleService battles, ResourceWallet wallet, IGameClock clock, Func<int> radarLevel,
            Func<ResearchEffect, double> researchMultiplier, Action onChanged, RadarTables tables = null)
        {
            this.tables = tables ?? RadarTables.Load();
            this.data = data;
            this.battles = battles;
            this.wallet = wallet;
            this.clock = clock;
            this.radarLevel = radarLevel;
            this.research = researchMultiplier ?? (_ => 1.0);
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
        }

        public int Level => radarLevel();
        public IReadOnlyList<RadarMissionData> Missions => data.world.radarMissions;
        public int MissionCount => 3 + Math.Min(3, Level / 3);
        public int MaxDifficulty => Math.Max(1, Math.Min(5, 1 + Level / 2));
        public long SecondsToRefresh => Math.Max(0, data.world.radarRefreshUtc - clock.UtcNowSeconds);

        public static int EnergyCost(int difficulty) => 5 + 3 * difficulty;

        /// <summary>Creates the list when it is empty or the hourly refresh is due. Returns true when it changed.</summary>
        public bool EnsureMissions()
        {
            if (Level <= 0) return false;
            if (data.world.radarMissions.Count > 0 && data.world.radarRefreshUtc > clock.UtcNowSeconds) return false;
            Generate();
            return true;
        }

        public RadarBlockReason Refresh(bool paid)
        {
            if (Level <= 0) return RadarBlockReason.RadarMissing;
            if (paid)
            {
                if (!wallet.TrySpend(ResourceType.Energy, RefreshEnergyCost)) return RadarBlockReason.NotEnoughEnergy;
            }
            else if (data.world.radarRefreshUtc > clock.UtcNowSeconds && data.world.radarMissions.Count > 0) return RadarBlockReason.RefreshNotReady;
            Generate();
            return RadarBlockReason.None;
        }

        private void Generate()
        {
            long now = clock.UtcNowSeconds;
            var rng = new Random((int)(now / RefreshSeconds) * 31 + Level + data.world.radarMissionsDone);
            data.world.radarMissions.Clear();
            var kinds = (RadarMissionKind[])Enum.GetValues(typeof(RadarMissionKind));
            for (int i = 0; i < MissionCount; i++)
            {
                data.world.radarMissions.Add(new RadarMissionData
                {
                    missionId = Guid.NewGuid().ToString("N"), kind = (int)kinds[rng.Next(kinds.Length)], difficulty = 1 + rng.Next(MaxDifficulty)
                });
            }
            data.world.radarRefreshUtc = now + RefreshSeconds;
            onChanged?.Invoke();
        }

        public RadarBlockReason Run(string missionId, out BattleReportData report)
        {
            report = null;
            if (Level <= 0) return RadarBlockReason.RadarMissing;
            RadarMissionData mission = data.world.radarMissions.Find(m => m.missionId == missionId);
            if (mission == null) return RadarBlockReason.UnknownMission;
            if (mission.done) return RadarBlockReason.AlreadyDone;

            var kind = (RadarMissionKind)mission.kind;
            BattleBlockReason result = battles.FightCustom("radar:" + kind, EnergyCost(mission.difficulty), 5000 + mission.difficulty * 13 + mission.kind,
                Enemies(kind, mission.difficulty), Rewards(kind, mission.difficulty), out report);
            if (result == BattleBlockReason.EmptySquad) return RadarBlockReason.EmptySquad;
            if (result != BattleBlockReason.None) return RadarBlockReason.NotEnoughEnergy;

            if (report.victory)
            {
                mission.done = true;
                data.world.radarMissionsDone++;
                GameStats.Add(StatKeys.RadarMissions, 1);
            }
            onChanged?.Invoke();
            return RadarBlockReason.None;
        }

        public List<CombatGroup> Enemies(RadarMissionKind kind, int difficulty)
        {
            RadarMissionDef table = tables.Get(kind);
            if (table != null && table.enemies.Count > 0)
            {
                var fromData = new List<KeyValuePair<ZombieKind, long>>();
                foreach (RadarEnemyDef e in table.enemies)
                    if (Enum.TryParse(e.zombie, out ZombieKind zombie)) fromData.Add(new KeyValuePair<ZombieKind, long>(zombie, e.baseCount + e.perDifficulty * difficulty));
                if (fromData.Count > 0) return StageCatalog.BuildZombies(fromData, difficulty * tables.zombieLevelPerDifficulty);
            }
            long d = difficulty;
            var list = new List<System.Collections.Generic.KeyValuePair<ZombieKind, long>>();
            switch (kind)
            {
                case RadarMissionKind.MutantHunt:
                    list.Add(Pair(ZombieKind.Walker, 8 + 3 * d)); list.Add(Pair(ZombieKind.ArmoredInfected, 3 + d)); list.Add(Pair(ZombieKind.AlphaMutant, 1));
                    break;
                case RadarMissionKind.RescueSurvivors:
                    list.Add(Pair(ZombieKind.Walker, 10 + 4 * d)); list.Add(Pair(ZombieKind.Runner, 4 + 2 * d));
                    break;
                case RadarMissionKind.LaboratoryExploration:
                case RadarMissionKind.HospitalExploration:
                    list.Add(Pair(ZombieKind.Walker, 8 + 3 * d)); list.Add(Pair(ZombieKind.ArmoredInfected, 2 + d));
                    break;
                default:
                    list.Add(Pair(ZombieKind.Walker, 8 + 4 * d)); list.Add(Pair(ZombieKind.Runner, 2 + d));
                    break;
            }
            return StageCatalog.BuildZombies(list, difficulty * 2);
        }

        private static KeyValuePair<ZombieKind, long> Pair(ZombieKind k, long n) => new KeyValuePair<ZombieKind, long>(k, n);

        public List<ResourceAmount> Rewards(RadarMissionKind kind, int difficulty)
        {
            RadarMissionDef table = tables.Get(kind);
            if (table != null && table.rewards.Count > 0)
            {
                double dataBonus = research(ResearchEffect.RewardBonus);
                var fromData = new List<ResourceAmount>();
                foreach (RadarRewardDef r in table.rewards)
                    if (Enum.TryParse(r.resource, out ResourceType type) && r.perDifficulty > 0)
                        fromData.Add(new ResourceAmount { type = type, amount = Math.Max(1, (long)(r.perDifficulty * difficulty * dataBonus)) });
                if (fromData.Count > 0) return fromData;
            }
            long d = difficulty;
            double bonus = research(ResearchEffect.RewardBonus);
            var list = new List<ResourceAmount>();
            void Add(ResourceType type, long amount) => list.Add(new ResourceAmount { type = type, amount = Math.Max(1, (long)(amount * bonus)) });
            switch (kind)
            {
                case RadarMissionKind.ZombieHunt: Add(ResourceType.Gold, 300 * d); Add(ResourceType.Steel, 150 * d); break;
                case RadarMissionKind.RescueSurvivors: Add(ResourceType.Food, 500 * d); Add(ResourceType.Gold, 200 * d); break;
                case RadarMissionKind.HospitalExploration: Add(ResourceType.Gold, 400 * d); Add(ResourceType.Food, 200 * d); break;
                case RadarMissionKind.LaboratoryExploration: Add(ResourceType.Gold, 500 * d); Add(ResourceType.Diamonds, d); break;
                case RadarMissionKind.ResourceGathering: Add(ResourceType.Wood, 600 * d); Add(ResourceType.Fuel, 300 * d); break;
                case RadarMissionKind.MutantHunt: Add(ResourceType.Gold, 800 * d); Add(ResourceType.Diamonds, 2 * d); break;
                default: Add(ResourceType.Steel, 500 * d); Add(ResourceType.Fuel, 250 * d); Add(ResourceType.Gold, 200 * d); break; // equipment recovery
            }
            return list;
        }
    }
}
