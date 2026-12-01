using System;
using Deadzone.Progress;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;

using Deadzone.Visuals;
namespace Deadzone.Combat
{
    public enum BattleBlockReason { None, UnknownStage, StageLocked, EmptySquad, NotEnoughEnergy, BaseOverrun, UnknownWave }

    public sealed class StageDefinition
    {
        public int stage;
        public int energyCost;
        public List<KeyValuePair<ZombieKind, long>> zombies = new List<KeyValuePair<ZombieKind, long>>();
        public bool isBoss;
    }

    /// <summary>Fixed PvE stage list. Stage n is zombie level n; every 10th stage is a boss stage.</summary>
    public static class StageCatalog
    {
        public const int StageCount = 30;
        public const int EnergyPerBattle = 5;

        /// <summary>Training Data dropped by a won fight: 460 at stage 1 rising evenly to 680 at stage 20, 680 from there on (design seed).</summary>
        public const long TrainingDataFirstStage = 460, TrainingDataStage20 = 680;

        public static long TrainingDataDrop(int level)
        {
            if (level <= 1) return TrainingDataFirstStage;
            if (level >= 20) return TrainingDataStage20;
            return TrainingDataFirstStage + (long)Math.Round((level - 1) * (TrainingDataStage20 - TrainingDataFirstStage) / 19.0);
        }

        public static StageDefinition Get(int stage)
        {
            if (stage < 1 || stage > StageCount) return null;
            var def = new StageDefinition { stage = stage, energyCost = EnergyPerBattle, isBoss = stage % 10 == 0 };
            def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 6 + 4L * stage));
            if (stage >= 2) def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, 2 + 2L * (stage / 2)));
            if (stage >= 4) def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, 1 + stage / 2));
            if (def.isBoss)
            {
                long bossCount = Math.Max(1L, stage / 10);
                if (ZombieCatalog.IsSpawnable(ZombieKind.AlphaMutant))
                    def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.AlphaMutant, bossCount));
                else
                    AddCount(def.zombies, ZombieKind.ArmoredInfected, bossCount + stage / 5);
            }
            return def;
        }

        /// <summary>Adds to an existing entry of the same kind (one combat group per kind) or appends a new one.</summary>
        internal static void AddCount(List<KeyValuePair<ZombieKind, long>> zombies, ZombieKind kind, long count)
        {
            for (int i = 0; i < zombies.Count; i++)
            {
                if (zombies[i].Key != kind) continue;
                zombies[i] = new KeyValuePair<ZombieKind, long>(kind, zombies[i].Value + count);
                return;
            }
            zombies.Add(new KeyValuePair<ZombieKind, long>(kind, count));
        }

        public static List<CombatGroup> BuildZombies(StageDefinition def) => BuildZombies(def.zombies, def.stage);

        public static List<CombatGroup> BuildZombies(IEnumerable<KeyValuePair<ZombieKind, long>> composition, int level)
        {
            var groups = new List<CombatGroup>();
            foreach (KeyValuePair<ZombieKind, long> entry in composition)
            {
                if (entry.Value > 0 && ZombieCatalog.IsSpawnable(entry.Key))
                    groups.Add(CombatGroup.FromZombie(entry.Key, entry.Value, level));
            }
            return groups;
        }
    }

    /// <summary>
    /// Runs PvE stages and base-defense waves: pays energy, simulates the fight, applies casualties (injured go to the hospital),
    /// grants rewards on victory (resources, hero experience) and stores a battle report. One fight at a time, validated first.
    /// </summary>
    public sealed class BattleService
    {
        public const int MaxReports = 20;
        public const int BaseHealthPerHeadquartersLevel = 500;
        public const int BaseHealthBase = 1000;
        public const int RepairSteelPerHealth = 1;

        private readonly PlayerData data;
        private readonly SquadService squad;
        private readonly TroopService troops;
        private readonly HospitalService hospital;
        private readonly HeroManager heroes;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Func<BuildingType, int> buildingLevel;
        private readonly Action onChanged;
        private bool busy;

        public BattleService(PlayerData data, SquadService squad, TroopService troops, HospitalService hospital, HeroManager heroes,
            ResourceWallet wallet, IGameClock clock, Func<BuildingType, int> buildingLevel, Action onChanged)
        {
            this.data = data;
            this.squad = squad;
            this.troops = troops;
            this.hospital = hospital;
            this.heroes = heroes;
            this.wallet = wallet;
            this.clock = clock;
            this.buildingLevel = buildingLevel;
            this.onChanged = onChanged;
            if (data.combat == null) data.combat = new CombatProgressData();
            if (data.battleReports == null) data.battleReports = new List<BattleReportData>();
        }

        /// <summary>Reward factor from research (RewardBonus). Set by Game; null = 1.</summary>
        public Func<double> RewardMultiplier { get; set; }

        public CombatProgressData Progress => data.combat;
        public IReadOnlyList<BattleReportData> Reports => data.battleReports;
        public int NextStage => Math.Min(StageCatalog.StageCount, data.combat.clearedStage + 1);
        public bool AllStagesCleared => data.combat.clearedStage >= StageCatalog.StageCount;

        public long MaxBaseHealth => BaseHealthBase + (long)BaseHealthPerHeadquartersLevel * Math.Max(0, buildingLevel(BuildingType.Headquarters));
        public long BaseHealth => data.combat.baseHealth < 0 ? MaxBaseHealth : Math.Min(data.combat.baseHealth, MaxBaseHealth);

        // ------------------------------------------------------------------ PvE stages

        public BattleBlockReason CanFightStage(int stage)
        {
            StageDefinition def = StageCatalog.Get(stage);
            if (def == null) return BattleBlockReason.UnknownStage;
            if (stage > data.combat.clearedStage + 1) return BattleBlockReason.StageLocked;
            if (squad.IsEmpty) return BattleBlockReason.EmptySquad;
            return wallet.Get(ResourceType.Energy) >= def.energyCost ? BattleBlockReason.None : BattleBlockReason.NotEnoughEnergy;
        }

        public BattleBlockReason FightStage(int stage, out BattleReportData report)
        {
            report = null;
            if (busy) return BattleBlockReason.EmptySquad;
            busy = true;
            try
            {
                BattleBlockReason reason = CanFightStage(stage);
                if (reason != BattleBlockReason.None) return reason;
                StageDefinition def = StageCatalog.Get(stage);
                if (!wallet.TrySpend(ResourceType.Energy, def.energyCost)) return BattleBlockReason.NotEnoughEnergy;

                var player = squad.BuildCombatGroups();
                var zombies = StageCatalog.BuildZombies(def);
                BattlePresentationSession.NoteCombatZombies(zombies);
                CombatResult result = CombatEngine.Run(player, zombies, SeedFor(stage));
                report = Finish("stage:" + stage, result, player, zombies, StageRewards(result, stage, def.isBoss));
                if (result.victory && stage > data.combat.clearedStage) data.combat.clearedStage = stage;
                Complete(result.victory);
                return BattleBlockReason.None;
            }
            finally { busy = false; }
        }

        /// <summary>A fight with a custom enemy and reward list (radar missions). Same squad, casualties, hospital and report rules as stages.</summary>
        public BattleBlockReason FightCustom(string title, int energyCost, int seedSalt, List<CombatGroup> zombies, List<ResourceAmount> rewards, out BattleReportData report, bool defense = false, List<CombatGroup> extraDefenders = null)
        {
            report = null;
            if (busy) return BattleBlockReason.EmptySquad;
            busy = true;
            try
            {
                if (defense ? CanDefend() != BattleBlockReason.None : squad.IsEmpty) return defense && BaseHealth <= 0 ? BattleBlockReason.BaseOverrun : BattleBlockReason.EmptySquad;
                if (wallet.Get(ResourceType.Energy) < energyCost) return BattleBlockReason.NotEnoughEnergy;
                if (energyCost > 0 && !wallet.TrySpend(ResourceType.Energy, energyCost)) return BattleBlockReason.NotEnoughEnergy;

                var player = defense ? BuildDefenders() : squad.BuildCombatGroups();
                if (defense && extraDefenders != null) player.AddRange(extraDefenders);
                BattlePresentationSession.NoteCombatZombies(zombies);
                CombatResult result = CombatEngine.Run(player, zombies, SeedFor(seedSalt));
                report = Finish(title, result, player, zombies, rewards);
                Complete(result.victory);
                return BattleBlockReason.None;
            }
            finally { busy = false; }
        }

        // ------------------------------------------------------------------ base defense

        public static StageDefinition WaveDefinition(int wave)
        {
            if (wave < 1) return null;
            var def = new StageDefinition { stage = wave, isBoss = wave % 5 == 0 };
            def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 8 + 5L * wave));
            def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, 3 + 2L * wave));
            if (wave >= 3) def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, 1 + wave));
            if (def.isBoss)
            {
                long bossCount = Math.Max(1L, wave / 10);
                ZombieKind preferred = wave % 10 == 0 ? ZombieKind.TitanBoss : ZombieKind.AlphaMutant;
                if (ZombieCatalog.IsSpawnable(preferred))
                    def.zombies.Add(new KeyValuePair<ZombieKind, long>(preferred, bossCount));
                else if (ZombieCatalog.IsSpawnable(ZombieKind.MutantBrute))
                    def.zombies.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.MutantBrute, bossCount));
                else
                    StageCatalog.AddCount(def.zombies, ZombieKind.ArmoredInfected, bossCount + wave / 5);
            }
            return def;
        }

        /// <summary>Defenders: the squad plus defense towers (damage) and walls (front-row health) from the buildings.</summary>
        public List<CombatGroup> BuildDefenders()
        {
            List<CombatGroup> groups = squad.BuildCombatGroups();
            int towers = buildingLevel(BuildingType.DefenseTurret);
            int walls = buildingLevel(BuildingType.DefensiveWall);
            if (towers > 0) groups.Add(CombatGroup.FromStructure("defense_tower", "combat.tower", 30.0 * towers, 20 + 2.0 * towers, 400 + 100.0 * towers, CombatRow.Back));
            if (walls > 0) groups.Add(CombatGroup.FromStructure("defense_wall", "combat.wall", 1, 40 + 5.0 * walls, 1000.0 * walls, CombatRow.Front));
            return groups;
        }

        public BattleBlockReason CanDefend()
        {
            if (BaseHealth <= 0) return BattleBlockReason.BaseOverrun;
            if (squad.IsEmpty && buildingLevel(BuildingType.DefenseTurret) <= 0 && buildingLevel(BuildingType.DefensiveWall) <= 0) return BattleBlockReason.EmptySquad;
            return BattleBlockReason.None;
        }

        public BattleBlockReason DefendWave(out BattleReportData report)
        {
            report = null;
            if (busy) return BattleBlockReason.EmptySquad;
            busy = true;
            try
            {
                BattleBlockReason reason = CanDefend();
                if (reason != BattleBlockReason.None) return reason;
                int wave = data.combat.defenseWave;
                StageDefinition def = WaveDefinition(wave);

                var player = BuildDefenders();
                var zombies = StageCatalog.BuildZombies(def);
                BattlePresentationSession.NoteCombatZombies(zombies);
                CombatResult result = CombatEngine.Run(player, zombies, SeedFor(1000 + wave));
                report = Finish("wave:" + wave, result, player, zombies, StageRewards(result, wave, def.isBoss));
                if (result.victory) data.combat.defenseWave = wave + 1;
                else
                {
                    long survivors = 0;
                    foreach (CombatGroup z in zombies) survivors += z.Alive;
                    data.combat.baseHealth = Math.Max(0, BaseHealth - survivors * 10);
                }
                Complete(result.victory);
                return BattleBlockReason.None;
            }
            finally { busy = false; }
        }

        /// <summary>Repairs missing base health for steel (1 per point). Returns the health restored.</summary>
        public long RepairBase()
        {
            long missing = MaxBaseHealth - BaseHealth;
            if (missing <= 0) return 0;
            long affordable = Math.Min(missing, wallet.Get(ResourceType.Steel) / RepairSteelPerHealth);
            if (affordable <= 0 || !wallet.TrySpend(ResourceType.Steel, affordable * RepairSteelPerHealth)) return 0;
            data.combat.baseHealth = BaseHealth + affordable;
            onChanged?.Invoke();
            return affordable;
        }

        // ------------------------------------------------------------------ shared

        private int SeedFor(int salt) => salt * 7919 + data.battleReports.Count + data.combat.battlesWon * 31 + data.combat.battlesLost * 17;

        private List<ResourceAmount> StageRewards(CombatResult result, int level, bool boss)
        {
            var rewards = new List<ResourceAmount>();
            if (!result.victory) return rewards;
            long gold = 0;
            foreach (CombatGroupReport g in result.groups)
            {
                if (g.side != CombatSide.Zombie) continue;
                ZombieDefinition z = ZombieDefinitionFor(g);
                if (z != null) gold += z.rewardGold * g.lost;
            }
            rewards.Add(new ResourceAmount { type = ResourceType.Gold, amount = Math.Max(1, gold) });
            rewards.Add(new ResourceAmount { type = ResourceType.Steel, amount = 20L * level });
            rewards.Add(new ResourceAmount { type = ResourceType.Food, amount = 30L * level });
            rewards.Add(new ResourceAmount { type = ResourceType.TrainingData, amount = StageCatalog.TrainingDataDrop(level) });
            if (boss) rewards.Add(new ResourceAmount { type = ResourceType.Diamonds, amount = 10 });
            double bonus = RewardMultiplier?.Invoke() ?? 1.0;
            foreach (ResourceAmount r in rewards) if (r.type != ResourceType.Diamonds) r.amount = (long)(r.amount * bonus);
            return rewards;
        }

        private static ZombieDefinition ZombieDefinitionFor(CombatGroupReport group)
        {
            foreach (ZombieDefinition d in ZombieCatalog.Definitions)
            {
                if (group.nameKey == d.nameKey) return d;
            }
            return null;
        }

        private BattleReportData Finish(string title, CombatResult result, List<CombatGroup> player, List<CombatGroup> zombies, List<ResourceAmount> rewards)
        {
            var report = new BattleReportData
            {
                reportId = Guid.NewGuid().ToString("N"), title = title, utc = clock.UtcNowSeconds, victory = result.victory, rounds = result.rounds,
                damageDealt = (long)result.totalDamageDealt, damageTaken = (long)result.totalDamageTaken
            };

            report.timeline = result.timeline;
            report.frontFellRound = BattleAdvisor.FrontFellRound(result.groups, result.timeline);
            foreach (CombatGroupReport g in result.groups)
            {
                report.lines.Add(new BattleReportLine { nameKey = g.nameKey, side = g.side, isHero = g.isHero, isStructure = g.isStructure, row = (int)g.row, initial = g.initialCount, lost = g.lost, damage = (long)g.damageDealt });
            }

            // Casualties come only from troop groups (heroes and structures are never lost).
            foreach (CombatGroup group in player)
            {
                if (group.isHero || group.isStructure || group.Lost <= 0) continue;
                long lost = group.Lost;
                long injured = hospital.ReceiveCasualties(group.id, lost);
                troops.AddTroops(group.id, -lost);
                report.casualties.Add(new TroopStackData { troopId = group.id, count = lost });
                if (injured > 0) report.injured.Add(new TroopStackData { troopId = group.id, count = injured });
            }
            ClampSquadToStock();

            if (result.victory)
            {
                foreach (ResourceAmount reward in rewards)
                {
                    long given = wallet.Add(reward.type, reward.amount);
                    report.rewards.Add(new ResourceAmount { type = reward.type, amount = given });
                }
                long xp = 0;
                foreach (CombatGroup z in zombies)
                {
                    ZombieDefinition d = ZombieCatalog.Get(z.zombie);
                    xp += d.rewardExperience * z.Lost;
                }
                var squadHeroes = new List<string>(squad.Squad.heroIds);
                if (squadHeroes.Count > 0)
                {
                    long each = Math.Max(1, xp / squadHeroes.Count);
                    foreach (string heroId in squadHeroes) report.heroExperience += heroes.AddExperience(heroId, each);
                }
            }

            long killed = 0;
            foreach (CombatGroup z in zombies) killed += z.Lost;
            GameStats.Add(StatKeys.ZombiesKilled, killed);

            data.battleReports.Insert(0, report);
            if (data.battleReports.Count > MaxReports) data.battleReports.RemoveRange(MaxReports, data.battleReports.Count - MaxReports);
            return report;
        }

        private void ClampSquadToStock()
        {
            data.squad.slots.RemoveAll(s => s.count <= 0 || troops.GetCount(s.troopId) <= 0);
            foreach (SquadSlotData slot in data.squad.slots) slot.count = Math.Min(slot.count, troops.GetCount(slot.troopId));
        }

        private void Complete(bool victory)
        {
            if (victory) GameStats.Add(StatKeys.BattlesWon, 1);
            if (victory) data.combat.battlesWon++; else data.combat.battlesLost++;
            troops.NotifyChanged();
            onChanged?.Invoke();
        }
    }
}
