using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.Alliance
{
    // PHASE 08.5 is an OFFLINE TEST SIMULATION like PHASE 08: rival alliances and the other members are simulated from the clock; there is no server.

    [Serializable]
    public sealed class TerritoryZoneData
    {
        public string zoneId;
        public string owner = "";        // "" = held by zombies, "ours", or the name of a simulated rival alliance
        public long shieldUntil;
        public List<TroopStackData> garrison = new List<TroopStackData>();
    }

    [Serializable]
    public sealed class FobData
    {
        public string zoneId;
        public long progress;
        public long required;
        public bool completed;
    }

    [Serializable]
    public sealed class TerritorySaveData
    {
        public bool initialized;
        public List<TerritoryZoneData> zones = new List<TerritoryZoneData>();
        public List<FobData> fobs = new List<FobData>();
        public long lastPointsUtc;
        public long weekPoints;
        public long week = -1;
        public long previousWeek = -1;
        public long previousWeekPoints;
        public long claimedWeek = -1;
        public long lastRaidSlot = -1;
        public long lastFobSimUtc;
    }

    public enum TerritoryResult
    {
        Success, NotInAlliance, NoPermission, UnknownZone, AlreadyOurs, Shielded, NotAdjacent, NoEnergyOrSquad, Defeat, NotOwned, AlreadyBuilt,
        NoFob, InvalidAmount, CannotAfford, NotEnoughTroops, OverCapacity, NothingToDo, NoRoom
    }

    /// <summary>
    /// Territory control (OFFLINE SIMULATION): a 4x3 map of zones, forward operation bases built together, zone occupation, garrisons, simulated rival
    /// raids and weekly territory points with rank rewards. The alliance home zone can never be raided away, so a player cannot be locked out.
    /// </summary>
    public sealed class TerritoryService
    {
        public const bool IsSimulated = true;
        public const int Columns = 4;
        public const int Rows = 3;
        public const int ShieldSeconds = 6 * 3600;
        public const int RaidSlotSeconds = 6 * 3600;
        public const int OccupyEnergy = 10;
        public const string Ours = "ours";
        public const string Home = "zone_0";
        public const int GarrisonBase = 200;
        public const int GarrisonPerLevel = 100;
        public const int FobGarrisonBonus = 300;

        private static readonly string[] Rivals = { "Ashen Wolves", "Crimson Tide", "Steel Phantoms" };

        private readonly AllianceService alliance;
        private readonly AllianceContext c;

        public TerritoryService(AllianceService alliance, AllianceContext context)
        {
            this.alliance = alliance;
            c = context;
            if (c.data.territory == null) c.data.territory = new TerritorySaveData();
        }

        public TerritorySaveData State => c.data.territory;
        private long Now => c.now();
        private long Week => ProgressTracker.WeekIndex(Now);
        private void Changed() => c.onChanged?.Invoke();

        public static int Level(string zoneId) { int i = Index(zoneId); return i < 0 ? 0 : 1 + (i / Columns) * 2 + (i % Columns) / 2; }
        public static int Index(string zoneId) => zoneId != null && zoneId.StartsWith("zone_") && int.TryParse(zoneId.Substring(5), out int i) && i >= 0 && i < Columns * Rows ? i : -1;
        public static string ZoneId(int index) => "zone_" + index;

        public static List<string> Neighbours(string zoneId)
        {
            var list = new List<string>();
            int i = Index(zoneId);
            if (i < 0) return list;
            int x = i % Columns, y = i / Columns;
            if (x > 0) list.Add(ZoneId(i - 1));
            if (x < Columns - 1) list.Add(ZoneId(i + 1));
            if (y > 0) list.Add(ZoneId(i - Columns));
            if (y < Rows - 1) list.Add(ZoneId(i + Columns));
            return list;
        }

        public TerritoryZoneData Zone(string zoneId) => State.zones.Find(z => z.zoneId == zoneId);
        public FobData Fob(string zoneId) => State.fobs.Find(f => f.zoneId == zoneId);
        public bool HasFob(string zoneId) => Fob(zoneId)?.completed ?? false;
        public IEnumerable<TerritoryZoneData> OwnedZones() { foreach (TerritoryZoneData z in State.zones) if (z.owner == Ours) yield return z; }
        public bool IsShielded(TerritoryZoneData z) => z.shieldUntil > Now;

        /// <summary>First use after joining: the home zone is ours, the bottom row belongs to simulated rivals, the rest is zombie-held.</summary>
        private void EnsureInitialized()
        {
            if (State.initialized) return;
            State.initialized = true;
            State.zones.Clear();
            for (int i = 0; i < Columns * Rows; i++)
            {
                string owner = i == 0 ? Ours : i / Columns == Rows - 1 ? Rivals[i % Rivals.Length] : "";
                State.zones.Add(new TerritoryZoneData { zoneId = ZoneId(i), owner = owner });
            }
            State.lastPointsUtc = Now;
            State.lastFobSimUtc = Now;
            State.lastRaidSlot = Now / RaidSlotSeconds;
            State.week = Week;
            Changed();
        }

        // ------------------------------------------------------------------ garrison

        public int GarrisonCapacity(string zoneId) => GarrisonBase + GarrisonPerLevel * Level(zoneId) + (HasFob(zoneId) ? FobGarrisonBonus : 0);

        public long GarrisonCount(string zoneId)
        {
            long n = 0;
            TerritoryZoneData z = Zone(zoneId);
            if (z != null) foreach (TroopStackData t in z.garrison) n += t.count;
            return n;
        }

        public long GarrisonPower(TerritoryZoneData z)
        {
            long power = 0;
            foreach (TroopStackData t in z.garrison) power += TroopCatalog.Get(t.troopId).combatPower * t.count;
            return power;
        }

        public TerritoryResult Station(string zoneId, IList<TroopStackData> army)
        {
            if (!alliance.Joined) return TerritoryResult.NotInAlliance;
            EnsureInitialized();
            TerritoryZoneData zone = Zone(zoneId);
            if (zone == null) return TerritoryResult.UnknownZone;
            if (zone.owner != Ours) return TerritoryResult.NotOwned;
            if (army == null || army.Count == 0) return TerritoryResult.NothingToDo;
            long total = 0;
            var seen = new HashSet<string>();
            foreach (TroopStackData t in army)
            {
                if (t == null || t.count <= 0 || TroopCatalog.Get(t.troopId) == null || !seen.Add(t.troopId)) return TerritoryResult.NothingToDo;
                if (c.troopCount(t.troopId) < t.count) return TerritoryResult.NotEnoughTroops;
                total += t.count;
            }
            if (GarrisonCount(zoneId) + total > GarrisonCapacity(zoneId)) return TerritoryResult.OverCapacity;
            foreach (TroopStackData t in army)
            {
                c.changeTroops(t.troopId, -t.count);
                TroopStackData e = zone.garrison.Find(x => x.troopId == t.troopId);
                if (e == null) zone.garrison.Add(new TroopStackData { troopId = t.troopId, count = t.count }); else e.count += t.count;
            }
            Changed();
            return TerritoryResult.Success;
        }

        public int Recall(string zoneId)
        {
            TerritoryZoneData zone = Zone(zoneId);
            if (zone == null) return 0;
            int kinds = 0;
            foreach (TroopStackData t in zone.garrison) if (t.count > 0) { c.changeTroops(t.troopId, t.count); kinds++; }
            zone.garrison.Clear();
            if (kinds > 0) Changed();
            return kinds;
        }

        // ------------------------------------------------------------------ occupation

        public bool CanReach(string zoneId)
        {
            foreach (string neighbour in Neighbours(zoneId))
            {
                TerritoryZoneData n = Zone(neighbour);
                if (n != null && n.owner == Ours) return true;
            }
            // A finished forward operation base extends the reach by one more step.
            foreach (FobData f in State.fobs)
            {
                if (!f.completed) continue;
                foreach (string near in Neighbours(f.zoneId)) if (Neighbours(near).Contains(zoneId)) return true;
            }
            return false;
        }

        public static List<KeyValuePair<ZombieKind, long>> Defenders(int level, bool rival)
        {
            double scale = rival ? 1.5 : 1.0;
            var list = new List<KeyValuePair<ZombieKind, long>>
            {
                new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, (long)((10 + 6L * level) * scale * 0.6)),
                new KeyValuePair<ZombieKind, long>(ZombieKind.ArmoredInfected, (long)((2 + level) * scale * 0.6) + 1)
            };
            if (level >= 4) list.Add(new KeyValuePair<ZombieKind, long>(ZombieKind.AlphaMutant, 1));
            return list;
        }

        public TerritoryResult Occupy(string zoneId, out BattleReportData report)
        {
            report = null;
            if (!alliance.Joined) return TerritoryResult.NotInAlliance;
            EnsureInitialized();
            if (!alliance.PlayerCan(AllianceAction.StartRally)) return TerritoryResult.NoPermission;
            TerritoryZoneData zone = Zone(zoneId);
            if (zone == null) return TerritoryResult.UnknownZone;
            if (zone.owner == Ours) return TerritoryResult.AlreadyOurs;
            if (IsShielded(zone)) return TerritoryResult.Shielded;
            if (!CanReach(zoneId)) return TerritoryResult.NotAdjacent;

            int level = Level(zoneId);
            List<CombatGroup> zombies = StageCatalog.BuildZombies(Defenders(level, zone.owner != ""), level * 3);
            var rewards = new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Gold, amount = 500L * level } };
            BattleBlockReason reason = c.battles.FightCustom("zone:" + zoneId, OccupyEnergy, 8000 + Index(zoneId), zombies, rewards, out report);
            if (reason != BattleBlockReason.None) return TerritoryResult.NoEnergyOrSquad;
            if (!report.victory) return TerritoryResult.Defeat;

            zone.owner = Ours;
            zone.shieldUntil = Now + ShieldSeconds;
            zone.garrison.Clear();
            alliance.AddReportInternal("territory", "territory.report.taken", true, level);
            alliance.AddContributionInternal(100L * level);
            Changed();
            return TerritoryResult.Success;
        }

        // ------------------------------------------------------------------ forward operation bases

        public static long FobRequired(int level) => 3000L * level;

        public TerritoryResult BuildFob(string zoneId)
        {
            if (!alliance.Joined) return TerritoryResult.NotInAlliance;
            EnsureInitialized();
            if (!alliance.PlayerCan(AllianceAction.StartTitanHunt)) return TerritoryResult.NoPermission; // R4: officers plan bases
            TerritoryZoneData zone = Zone(zoneId);
            if (zone == null) return TerritoryResult.UnknownZone;
            if (zone.owner != Ours) return TerritoryResult.NotOwned;
            if (Fob(zoneId) != null) return TerritoryResult.AlreadyBuilt;
            State.fobs.Add(new FobData { zoneId = zoneId, required = FobRequired(Level(zoneId)) });
            Changed();
            return TerritoryResult.Success;
        }

        /// <summary>Joint construction: a member pays materials and the base advances. 10 units = 1 point.</summary>
        public TerritoryResult Contribute(string zoneId, ResourceType resource, long amount)
        {
            if (!alliance.Joined) return TerritoryResult.NotInAlliance;
            FobData fob = Fob(zoneId);
            if (fob == null || fob.completed) return TerritoryResult.NoFob;
            if (resource != ResourceType.Steel && resource != ResourceType.Wood && resource != ResourceType.Gold || amount < 100 || amount > 100000) return TerritoryResult.InvalidAmount;
            long points = Math.Min(amount / 10, fob.required - fob.progress);
            long cost = points * 10;
            if (points <= 0 || !c.wallet.TrySpend(resource, cost)) return TerritoryResult.CannotAfford;
            fob.progress += points;
            alliance.AddContributionInternal(points / 10 + 1);
            if (fob.progress >= fob.required) Finish(fob);
            Changed();
            return TerritoryResult.Success;
        }

        private void Finish(FobData fob)
        {
            fob.completed = true;
            fob.progress = fob.required;
            alliance.AddReportInternal("territory", "territory.report.fob", true, Level(fob.zoneId));
        }

        // ------------------------------------------------------------------ points and weekly rewards

        public long PointsPerHour()
        {
            long total = 0;
            foreach (TerritoryZoneData z in OwnedZones()) total += (long)(Level(z.zoneId) * 10 * (HasFob(z.zoneId) ? 1.5 : 1.0));
            return total;
        }

        private long RivalPoints(int index, double weekFraction) => (long)((20 + index * 8) * 24 * 7 * weekFraction);

        public struct Standing
        {
            public string name;
            public long points;
            public bool ours;
        }

        public List<Standing> Standings() => BuildStandings(((Now / (double)ProgressTracker.SecondsPerDay + 3.0) % 7.0) / 7.0, State.weekPoints);

        private List<Standing> BuildStandings(double fraction, long ours)
        {
            var list = new List<Standing> { new Standing { name = alliance.State.name, points = ours, ours = true } };
            for (int i = 0; i < Rivals.Length; i++) list.Add(new Standing { name = Rivals[i], points = RivalPoints(i, fraction) });
            list.Sort((a, b) => b.points.CompareTo(a.points));
            return list;
        }

        public int PreviousRank => State.previousWeek < 0 ? 0 : BuildStandings(1.0, State.previousWeekPoints).FindIndex(s => s.ours) + 1;
        public bool CanClaimWeekly => alliance.Joined && State.previousWeek >= 0 && State.claimedWeek != State.previousWeek;

        public static List<ResourceAmount> WeeklyRewards(int rank)
        {
            long diamonds = rank == 1 ? 80 : rank == 2 ? 50 : rank == 3 ? 30 : 10;
            return new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Diamonds, amount = diamonds }, new ResourceAmount { type = ResourceType.Steel, amount = diamonds * 100 } };
        }

        public TerritoryResult ClaimWeekly()
        {
            if (!CanClaimWeekly) return TerritoryResult.NothingToDo;
            List<ResourceAmount> rewards = WeeklyRewards(PreviousRank);
            if (!c.tracker.CanReceive(rewards)) return TerritoryResult.NoRoom;
            State.claimedWeek = State.previousWeek; // recorded before paying
            c.tracker.Grant(rewards);
            Changed();
            return TerritoryResult.Success;
        }

        // ------------------------------------------------------------------ time

        /// <summary>Points, simulated base building, rival raids and the week change. Safe after an offline break. Leaving the alliance releases everything.</summary>
        public void Process()
        {
            if (!alliance.Joined)
            {
                if (State.initialized) Release();
                return;
            }
            EnsureInitialized();
            bool changed = false;

            long hours = (Now - State.lastPointsUtc) / 3600;
            if (hours > 0)
            {
                State.weekPoints += PointsPerHour() * hours;
                State.lastPointsUtc += hours * 3600;
                changed = true;
            }

            // Simulated members work on unfinished bases: each hour adds a share of their power.
            long simHours = (Now - State.lastFobSimUtc) / 3600;
            if (simHours > 0)
            {
                State.lastFobSimUtc += simHours * 3600;
                long perHour = 0;
                foreach (AllianceMemberData m in alliance.State.members) if (!m.isPlayer) perHour += m.power / 200;
                foreach (FobData f in State.fobs)
                {
                    if (f.completed) continue;
                    f.progress = Math.Min(f.required, f.progress + perHour * simHours);
                    if (f.progress >= f.required) Finish(f);
                    changed = true;
                }
            }

            changed |= ProcessRaids();

            if (State.week != Week)
            {
                State.previousWeek = State.week;
                State.previousWeekPoints = State.weekPoints;
                State.week = Week;
                State.weekPoints = 0;
                changed = true;
            }
            if (changed) Changed();
        }

        private bool ProcessRaids()
        {
            long slotNow = Now / RaidSlotSeconds;
            if (State.lastRaidSlot < 0) State.lastRaidSlot = slotNow;
            long first = Math.Max(State.lastRaidSlot + 1, slotNow - 7);
            bool any = false;
            for (long slot = first; slot <= slotNow; slot++)
            {
                var targets = new List<TerritoryZoneData>();
                foreach (TerritoryZoneData z in OwnedZones()) if (z.zoneId != Home && !IsShieldedAt(z, slot * RaidSlotSeconds)) targets.Add(z);
                if (targets.Count == 0) continue;
                TerritoryZoneData target = targets[(int)(slot % targets.Count)];
                int level = Level(target.zoneId);
                long attack = (long)(4000L * level * (1.0 + (slot % 3) * 0.2));
                long defense = level * 2500L + GarrisonPower(target) + (HasFob(target.zoneId) ? 3000 : 0);
                if (attack > defense)
                {
                    foreach (TroopStackData t in target.garrison) if (t.count > 0) c.injure(t.troopId, t.count);
                    target.garrison.Clear();
                    target.owner = Rivals[(int)(slot % Rivals.Length)];
                    alliance.AddReportInternal("territory", "territory.report.lost", false, level);
                }
                else
                {
                    foreach (TroopStackData t in target.garrison)
                    {
                        long lost = t.count / 10;
                        if (lost > 0) { c.injure(t.troopId, lost); t.count -= lost; }
                    }
                    alliance.AddReportInternal("territory", "territory.report.held", true, level);
                }
                any = true;
            }
            if (slotNow > State.lastRaidSlot) State.lastRaidSlot = slotNow;
            return any;
        }

        private static bool IsShieldedAt(TerritoryZoneData z, long utc) => z.shieldUntil > utc;

        private void Release()
        {
            foreach (TerritoryZoneData z in State.zones)
                foreach (TroopStackData t in z.garrison) if (t.count > 0) c.changeTroops(t.troopId, t.count);
            c.data.territory = new TerritorySaveData();
            Changed();
        }
    }
}
