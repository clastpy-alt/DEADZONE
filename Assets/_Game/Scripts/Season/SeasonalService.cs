using System;
using System.Collections.Generic;
using Deadzone.Alliance;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.Season
{
    // PHASE 11 is an OFFLINE TEST SIMULATION: other servers and the allied players are simulated from the clock. There is no server.

    [Serializable]
    public sealed class ConvoyData
    {
        public string convoyId;
        public int risk;                 // ConvoyRisk
        public List<TroopStackData> troops = new List<TroopStackData>();
        public long startUtc;
        public long endUtc;
    }

    [Serializable]
    public sealed class SeasonFrontData
    {
        public int week = -1;
        public long maxHp;
        public long hp;
        public long endUtc;
        public long lastSimUtc;
        public long attemptsDay = -1;
        public int attemptsUsed;
        public long playerDamage;
        public bool won;
        public bool claimed;
    }

    [Serializable]
    public sealed class SeasonShopData
    {
        public string itemId;
        public int count;
    }

    /// <summary>Save-version-14 season data. Only this block is reset when a season ends; buildings, heroes, research, troops and cosmetics are never touched.</summary>
    [Serializable]
    public sealed class SeasonSaveData
    {
        public long season = -1;
        public long points;
        public long crystals;
        public List<ConvoyData> convoys = new List<ConvoyData>();
        public long convoyDay = -1;
        public int convoysToday;
        public SeasonFrontData front = new SeasonFrontData();
        public int frontsWon;
        public long huntDay = -1;
        public int huntsToday;
        public List<SeasonShopData> shop = new List<SeasonShopData>();
        public List<int> milestonesClaimed = new List<int>();
        public long previousSeason = -1;
        public long previousPoints;
        public long claimedSeason = -1;
    }

    /// <summary>Explicit values: never renumber.</summary>
    public enum ConvoyRisk { Low = 0, Medium = 1, High = 2 }

    public enum SeasonResult
    {
        Success, UnknownRisk, NotEnoughTroops, TooFewTroops, CannotAfford, DailyLimit, NothingToDo, NoRoom, NotAvailable, NoEnergyOrSquad, UnknownItem, UnknownZone, AlreadyClaimed
    }

    public sealed class QuarantineZone
    {
        public string id;
        public int level;
    }

    public sealed class SeasonShopItem
    {
        public string id;
        public long crystalCost;
        public int seasonLimit;
        public ResourceType? resource;
        public long amount;
        public string cosmetic;
    }

    /// <summary>
    /// Seasonal conquest (OFFLINE SIMULATION): 28-day seasons with Operation Black Cargo convoys of three risk levels, weekly front battles shared with
    /// simulated allies, quarantine-zone mutant hunts, season crystals and shop, milestones and a simulated cross-server ranking.
    /// A season change resets this block only; permanent progress is never affected.
    /// </summary>
    public sealed class SeasonalService
    {
        public const bool IsSimulated = true;
        public const long AnchorUtc = 1795392000L;      // 2026-11-23 00:00 UTC
        public const int SeasonDays = 28;
        public const int DailyConvoys = 3;
        public const int DailyHunts = 5;
        public const int FrontAttemptsPerDay = 3;
        public const int FrontEnergy = 10;
        public const int HuntEnergy = 10;
        public const int HuntFuel = 200;
        public const long FrontHpBase = 1_000_000;
        public const long FrontPlayerHp = 150_000;
        public const long SimAllyDamagePerHour = 4800;

        public static readonly long[] ConvoyFuel = { 100, 250, 500 };
        public static readonly int[] ConvoyHours = { 1, 2, 4 };
        public static readonly long[] ConvoyMinTroops = { 20, 50, 100 };
        public static readonly double[] ConvoyBaseChance = { 0.85, 0.65, 0.45 };
        public static readonly long[] ConvoyPower = { 3000, 12000, 40000 };
        public static readonly double[] ConvoyLoss = { 0.05, 0.15, 0.30 };
        public static readonly long[] ConvoyCargo = { 1500, 4000, 9000 };
        public static readonly long[] ConvoyCrystals = { 10, 30, 80 };
        public static readonly long[] ConvoyPoints = { 10, 30, 80 };

        public static readonly QuarantineZone[] Quarantine =
        {
            new QuarantineZone { id = "q1", level = 3 }, new QuarantineZone { id = "q2", level = 6 }, new QuarantineZone { id = "q3", level = 9 }
        };

        public static readonly SeasonShopItem[] Shop =
        {
            new SeasonShopItem { id = "gold", crystalCost = 120, seasonLimit = 5, resource = ResourceType.Gold, amount = 8000 },
            new SeasonShopItem { id = "diamonds", crystalCost = 200, seasonLimit = 3, resource = ResourceType.Diamonds, amount = 20 },
            new SeasonShopItem { id = "frame", crystalCost = 500, seasonLimit = 1, cosmetic = "hunter" }
        };

        public static readonly long[] MilestonePoints = { 200, 600, 1500, 3000 };

        private static readonly string[] Servers = { "Server 2", "Server 3", "Server 4", "Server 5", "Server 6" };

        private readonly AllianceContext c;

        /// <summary>Unlocks a cosmetic frame (set by Game).</summary>
        public Action<string> GrantCosmetic { get; set; }

        public SeasonalService(AllianceContext context)
        {
            c = context;
            if (c.data.season == null) c.data.season = new SeasonSaveData();
            if (c.data.season.front == null) c.data.season.front = new SeasonFrontData();
        }

        public SeasonSaveData State => c.data.season;
        private long Now => c.now();
        private long Today => ProgressTracker.DayIndex(Now);
        private void Changed() => c.onChanged?.Invoke();

        public long SeasonIndex => Math.Max(0, (Now - AnchorUtc) / (SeasonDays * 86400L));
        public long SecondsLeft => AnchorUtc + (SeasonIndex + 1) * SeasonDays * 86400L - Now;
        public int WeekInSeason => (int)(Math.Max(0, Now - AnchorUtc) % (SeasonDays * 86400L) / (7 * 86400L));

        // ------------------------------------------------------------------ Operation Black Cargo

        public int ConvoysLeft => State.convoyDay == Today ? Math.Max(0, DailyConvoys - State.convoysToday) : DailyConvoys;

        private long Power(IEnumerable<TroopStackData> troops)
        {
            long power = 0;
            foreach (TroopStackData t in troops) power += TroopCatalog.Get(t.troopId).combatPower * t.count;
            return power;
        }

        public static double SuccessChance(int risk, long power)
        {
            double bonus = Math.Min(0.15, 0.15 * power / ConvoyPower[risk]);
            return Math.Min(0.95, ConvoyBaseChance[risk] + bonus);
        }

        public SeasonResult StartConvoy(ConvoyRisk risk, IList<TroopStackData> army)
        {
            int r = (int)risk;
            if (r < 0 || r >= 3) return SeasonResult.UnknownRisk;
            if (army == null || army.Count == 0) return SeasonResult.NothingToDo;
            EnsureSeason();
            if (State.convoyDay != Today) { State.convoyDay = Today; State.convoysToday = 0; }
            if (State.convoysToday >= DailyConvoys) return SeasonResult.DailyLimit;

            long total = 0;
            var seen = new HashSet<string>();
            foreach (TroopStackData t in army)
            {
                if (t == null || t.count <= 0 || TroopCatalog.Get(t.troopId) == null || !seen.Add(t.troopId)) return SeasonResult.NothingToDo;
                if (c.troopCount(t.troopId) < t.count) return SeasonResult.NotEnoughTroops;
                total += t.count;
            }
            if (total < ConvoyMinTroops[r]) return SeasonResult.TooFewTroops;
            if (!c.wallet.TrySpend(ResourceType.Fuel, ConvoyFuel[r])) return SeasonResult.CannotAfford;

            var convoy = new ConvoyData { convoyId = Guid.NewGuid().ToString("N"), risk = r, startUtc = Now, endUtc = Now + ConvoyHours[r] * 3600L };
            foreach (TroopStackData t in army)
            {
                c.changeTroops(t.troopId, -t.count);
                convoy.troops.Add(new TroopStackData { troopId = t.troopId, count = t.count });
            }
            State.convoys.Add(convoy);
            State.convoysToday++;
            Changed();
            return SeasonResult.Success;
        }

        private int ProcessConvoys()
        {
            int done = 0;
            for (int i = State.convoys.Count - 1; i >= 0; i--)
            {
                ConvoyData convoy = State.convoys[i];
                if (convoy.endUtc > Now) continue;
                State.convoys.RemoveAt(i); // removed first: a convoy arrives exactly once
                int r = Math.Max(0, Math.Min(2, convoy.risk));
                long power = Power(convoy.troops);
                double roll = new Random(Math.Abs(convoy.convoyId.GetHashCode())).NextDouble();
                bool success = roll < SuccessChance(r, power);

                foreach (TroopStackData t in convoy.troops)
                {
                    long lost = success ? 0 : (long)Math.Ceiling(t.count * ConvoyLoss[r]);
                    if (lost > 0) c.injure(t.troopId, lost);
                    c.changeTroops(t.troopId, t.count - lost);
                }

                if (success)
                {
                    c.wallet.Add(ResourceType.Steel, ConvoyCargo[r]);
                    c.wallet.Add(ResourceType.Gold, ConvoyCargo[r]);
                    c.wallet.Add(ResourceType.Fuel, ConvoyCargo[r] / 2);
                    State.crystals += ConvoyCrystals[r];
                    State.points += ConvoyPoints[r];
                }
                else State.crystals += 1;
                done++;
            }
            return done;
        }

        // ------------------------------------------------------------------ weekly front

        public bool FrontOpen => !State.front.won && State.front.week == WeekInSeason && Now < State.front.endUtc && State.front.maxHp > 0;
        public int FrontAttemptsLeft => State.front.attemptsDay == Today ? Math.Max(0, FrontAttemptsPerDay - State.front.attemptsUsed) : FrontAttemptsPerDay;

        private void EnsureFront()
        {
            int week = WeekInSeason;
            if (State.front.week == week) return;
            long weekEnd = AnchorUtc + SeasonIndex * SeasonDays * 86400L + (week + 1) * 7 * 86400L;
            State.front = new SeasonFrontData
            {
                week = week, maxHp = (long)(FrontHpBase * (1 + week * 0.5) * (1 + SeasonIndex * 0.1)), endUtc = weekEnd, lastSimUtc = Now
            };
            State.front.hp = State.front.maxHp;
        }

        public SeasonResult AttackFront(out BattleReportData report)
        {
            report = null;
            EnsureSeason();
            Process();
            if (!FrontOpen) return SeasonResult.NotAvailable;
            if (State.front.attemptsDay != Today) { State.front.attemptsDay = Today; State.front.attemptsUsed = 0; }
            if (State.front.attemptsUsed >= FrontAttemptsPerDay) return SeasonResult.DailyLimit;

            CombatGroup boss = CombatGroup.FromZombie(ZombieKind.MutantBrute, 1, 3 + State.front.week * 2);
            boss.hpPerUnit = FrontPlayerHp * (1 + State.front.week);
            boss.totalHp = boss.hpPerUnit;
            BattleBlockReason reason = c.battles.FightCustom("front:" + State.front.week, FrontEnergy, 9500 + State.front.week, new List<CombatGroup> { boss }, new List<ResourceAmount>(), out report);
            if (reason != BattleBlockReason.None) return SeasonResult.NoEnergyOrSquad;

            State.front.attemptsUsed++;
            long damage = Math.Min(State.front.hp, Math.Max(0, report.damageDealt));
            State.front.hp -= damage;
            State.front.playerDamage += damage;
            State.points += damage / 1000;
            if (State.front.hp <= 0) WinFront();
            Changed();
            return SeasonResult.Success;
        }

        private void WinFront()
        {
            State.front.won = true;
            State.frontsWon++;
            State.points += 500;
        }

        public bool CanClaimFront => State.front.won && !State.front.claimed && State.front.playerDamage > 0;

        public List<ResourceAmount> FrontRewards() => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Gold, amount = 4000L * (State.front.week + 1) },
            new ResourceAmount { type = ResourceType.Diamonds, amount = 25L * (State.front.week + 1) }
        };

        public SeasonResult ClaimFront()
        {
            if (!CanClaimFront) return SeasonResult.NothingToDo;
            List<ResourceAmount> rewards = FrontRewards();
            if (!c.tracker.CanReceive(rewards)) return SeasonResult.NoRoom;
            State.front.claimed = true; // recorded before paying
            c.tracker.Grant(rewards);
            State.crystals += 100;
            Changed();
            return SeasonResult.Success;
        }

        private bool ProcessFront()
        {
            EnsureFront();
            SeasonFrontData f = State.front;
            if (f.won || f.maxHp <= 0) return false;
            long until = Math.Min(Now, f.endUtc);
            long hours = (until - f.lastSimUtc) / 3600;
            if (hours <= 0) return false;
            f.lastSimUtc += hours * 3600;
            f.hp = Math.Max(0, f.hp - hours * SimAllyDamagePerHour * 8);
            if (f.hp <= 0) WinFront();
            return true;
        }

        // ------------------------------------------------------------------ quarantine zones

        public int HuntsLeft => State.huntDay == Today ? Math.Max(0, DailyHunts - State.huntsToday) : DailyHunts;

        public SeasonResult HuntMutants(string zoneId, out BattleReportData report)
        {
            report = null;
            QuarantineZone zone = Array.Find(Quarantine, q => q.id == zoneId);
            if (zone == null) return SeasonResult.UnknownZone;
            EnsureSeason();
            if (State.huntDay != Today) { State.huntDay = Today; State.huntsToday = 0; }
            if (State.huntsToday >= DailyHunts) return SeasonResult.DailyLimit;
            if (c.wallet.Get(ResourceType.Fuel) < HuntFuel) return SeasonResult.CannotAfford;

            var composition = new List<KeyValuePair<ZombieKind, long>>
            {
                new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, 4 + zone.level),
                new KeyValuePair<ZombieKind, long>(ZombieKind.MutantBrute, 1 + zone.level / 3),
                new KeyValuePair<ZombieKind, long>(ZombieKind.AlphaMutant, zone.level >= 6 ? 1 : 0)
            };
            var rewards = new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Gold, amount = 600L * zone.level } };
            BattleBlockReason reason = c.battles.FightCustom("quarantine:" + zoneId, HuntEnergy, 9800 + zone.level, StageCatalog.BuildZombies(composition, zone.level * 2), rewards, out report);
            if (reason != BattleBlockReason.None) return SeasonResult.NoEnergyOrSquad;

            c.wallet.TrySpend(ResourceType.Fuel, HuntFuel); // paid after the fight started: a refused fight costs nothing
            State.huntsToday++;
            if (report.victory)
            {
                State.crystals += 15L * zone.level;
                State.points += 20L * zone.level;
            }
            Changed();
            return SeasonResult.Success;
        }

        // ------------------------------------------------------------------ shop and milestones

        public int ShopLeft(SeasonShopItem item) => Math.Max(0, item.seasonLimit - (State.shop.Find(s => s.itemId == item.id)?.count ?? 0));

        public SeasonResult Buy(string itemId)
        {
            SeasonShopItem item = Array.Find(Shop, s => s.id == itemId);
            if (item == null) return SeasonResult.UnknownItem;
            EnsureSeason();
            if (ShopLeft(item) <= 0) return SeasonResult.DailyLimit;
            if (State.crystals < item.crystalCost) return SeasonResult.CannotAfford;
            if (item.resource.HasValue && c.wallet.GetCapacity(item.resource.Value) - c.wallet.Get(item.resource.Value) < item.amount) return SeasonResult.NoRoom;

            State.crystals -= item.crystalCost;
            SeasonShopData data = State.shop.Find(s => s.itemId == itemId);
            if (data == null) { data = new SeasonShopData { itemId = itemId }; State.shop.Add(data); }
            data.count++;
            if (item.resource.HasValue) c.wallet.Add(item.resource.Value, item.amount);
            if (item.cosmetic != null) GrantCosmetic?.Invoke("season_" + (SeasonIndex + 1) + "_" + item.cosmetic);
            Changed();
            return SeasonResult.Success;
        }

        public static List<ResourceAmount> MilestoneRewards(int index) => new List<ResourceAmount>
        {
            new ResourceAmount { type = ResourceType.Diamonds, amount = 10L * (index + 1) },
            new ResourceAmount { type = ResourceType.Steel, amount = 1500L * (index + 1) }
        };

        public bool MilestoneReached(int index) => index >= 0 && index < MilestonePoints.Length && State.points >= MilestonePoints[index];

        public SeasonResult ClaimMilestone(int index)
        {
            if (index < 0 || index >= MilestonePoints.Length) return SeasonResult.NothingToDo;
            EnsureSeason();
            if (!MilestoneReached(index)) return SeasonResult.NothingToDo;
            if (State.milestonesClaimed.Contains(index)) return SeasonResult.AlreadyClaimed;
            List<ResourceAmount> rewards = MilestoneRewards(index);
            if (!c.tracker.CanReceive(rewards)) return SeasonResult.NoRoom;
            State.milestonesClaimed.Add(index); // recorded before paying
            c.tracker.Grant(rewards);
            Changed();
            return SeasonResult.Success;
        }

        // ------------------------------------------------------------------ simulated cross-server ranking

        public struct ServerStanding
        {
            public string name;
            public long score;
            public bool ours;
        }

        private long SimServerScore(int index, double seasonFraction) => (long)((150 + index * 70) * SeasonDays * seasonFraction);

        public List<ServerStanding> Standings()
        {
            double fraction = Math.Min(1.0, Math.Max(0.0, (Now - AnchorUtc) % (SeasonDays * 86400L) / (double)(SeasonDays * 86400L)));
            return BuildStandings(fraction, State.points);
        }

        private List<ServerStanding> BuildStandings(double fraction, long ours)
        {
            var list = new List<ServerStanding> { new ServerStanding { name = "Server 1", score = ours + (long)(8 * 25 * SeasonDays * fraction), ours = true } };
            for (int i = 0; i < Servers.Length; i++) list.Add(new ServerStanding { name = Servers[i], score = SimServerScore(i, fraction) });
            list.Sort((a, b) => b.score.CompareTo(a.score));
            return list;
        }

        public int PreviousRank => State.previousSeason < 0 ? 0 : BuildStandings(1.0, State.previousPoints).FindIndex(s => s.ours) + 1;
        public bool CanClaimServerReward => State.previousSeason >= 0 && State.claimedSeason != State.previousSeason;

        public static List<ResourceAmount> ServerRewards(int rank)
        {
            long diamonds = rank == 1 ? 300 : rank == 2 ? 200 : rank == 3 ? 120 : 40;
            return new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Diamonds, amount = diamonds }, new ResourceAmount { type = ResourceType.Gold, amount = diamonds * 100 } };
        }

        public SeasonResult ClaimServerReward()
        {
            if (!CanClaimServerReward) return SeasonResult.NothingToDo;
            List<ResourceAmount> rewards = ServerRewards(PreviousRank);
            if (!c.tracker.CanReceive(rewards)) return SeasonResult.NoRoom;
            State.claimedSeason = State.previousSeason; // recorded before paying
            c.tracker.Grant(rewards);
            Changed();
            return SeasonResult.Success;
        }

        // ------------------------------------------------------------------ season change and time

        /// <summary>Starts the current season when the clock has moved into one. Convoys at sea arrive first; then only this season block is reset.</summary>
        public void EnsureSeason()
        {
            long season = SeasonIndex;
            if (State.season == season) return;
            ProcessConvoys();
            if (State.season >= 0)
            {
                State.previousSeason = State.season;
                State.previousPoints = State.points;
            }
            State.season = season;
            State.points = 0;
            State.crystals = 0; // season resources do not carry over
            State.convoyDay = -1;
            State.convoysToday = 0;
            State.front = new SeasonFrontData();
            State.frontsWon = 0;
            State.huntDay = -1;
            State.huntsToday = 0;
            State.shop.Clear();
            State.milestonesClaimed.Clear();
            Changed();
        }

        public void Process()
        {
            EnsureSeason();
            bool changed = ProcessConvoys() > 0;
            changed |= ProcessFront();
            if (changed) Changed();
        }
    }
}
