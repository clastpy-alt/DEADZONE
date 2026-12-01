using System;
using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using Deadzone.World;

namespace Deadzone.Alliance
{
    public sealed partial class AllianceService
    {
        public const int RallyJoinSeconds = 300;
        public const int ReinforceSeconds = 1800;
        public const int TitanHours = 24;
        public const long TitanHpPerLevel = 600000;
        public const int TitanAttemptsPerDay = 3;
        public const int TitanEnergyCost = 10;
        public const long TitanPlayerHp = 150000;
        public const int GarrisonBase = 200;
        public const int GarrisonPerRank = 100;

        // ------------------------------------------------------------------ garrison and reinforcement

        public int GarrisonCapacity => GarrisonBase + GarrisonPerRank * (int)PlayerRank;
        public long GarrisonCount { get { long n = 0; foreach (TroopStackData t in State.garrison) n += t.count; return n; } }

        private static long Total(IEnumerable<TroopStackData> troops) { long n = 0; foreach (TroopStackData t in troops) n += t.count; return n; }

        private AllianceResult TakeTroops(IList<TroopStackData> army, out List<TroopStackData> taken)
        {
            taken = new List<TroopStackData>();
            if (army == null || army.Count == 0) return AllianceResult.NothingToDo;
            var seen = new HashSet<string>();
            foreach (TroopStackData t in army)
            {
                if (t == null || t.count <= 0 || TroopCatalog.Get(t.troopId) == null || !seen.Add(t.troopId)) return AllianceResult.InvalidAmount;
                if (c.troopCount(t.troopId) < t.count) return AllianceResult.NotEnoughTroops;
            }
            foreach (TroopStackData t in army)
            {
                c.changeTroops(t.troopId, -t.count);
                taken.Add(new TroopStackData { troopId = t.troopId, count = t.count });
            }
            return AllianceResult.Success;
        }

        private static void Merge(List<TroopStackData> into, IEnumerable<TroopStackData> add)
        {
            foreach (TroopStackData t in add)
            {
                TroopStackData e = into.Find(x => x.troopId == t.troopId);
                if (e == null) into.Add(new TroopStackData { troopId = t.troopId, count = t.count }); else e.count += t.count;
            }
        }

        public AllianceResult Garrison(IList<TroopStackData> army)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (army != null && GarrisonCount + Total(army) > GarrisonCapacity) return AllianceResult.InvalidAmount;
            AllianceResult r = TakeTroops(army, out List<TroopStackData> taken);
            if (r != AllianceResult.Success) return r;
            Merge(State.garrison, taken);
            Changed();
            return AllianceResult.Success;
        }

        public int RecallGarrison()
        {
            int kinds = 0;
            foreach (TroopStackData t in State.garrison) { if (t.count > 0) { c.changeTroops(t.troopId, t.count); kinds++; } }
            State.garrison.Clear();
            if (kinds > 0) Changed();
            return kinds;
        }

        /// <summary>Sends troops to help a member for half an hour; they return with credits and contribution.</summary>
        public AllianceResult Reinforce(string memberId, IList<TroopStackData> army)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            AllianceMemberData target = Member(memberId);
            if (target == null || target.isPlayer) return AllianceResult.UnknownMember;
            AllianceResult r = TakeTroops(army, out List<TroopStackData> taken);
            if (r != AllianceResult.Success) return r;
            State.reinforcements.Add(new ReinforcementData { memberId = memberId, troops = taken, returnUtc = Now + ReinforceSeconds });
            Changed();
            return AllianceResult.Success;
        }

        private int ProcessReinforcements()
        {
            int back = 0;
            for (int i = State.reinforcements.Count - 1; i >= 0; i--)
            {
                ReinforcementData r = State.reinforcements[i];
                if (r.returnUtc > Now) continue;
                State.reinforcements.RemoveAt(i); // removed before paying: cannot return twice
                long power = 0;
                foreach (TroopStackData t in r.troops)
                {
                    c.changeTroops(t.troopId, t.count);
                    power += TroopCatalog.Get(t.troopId).combatPower * t.count;
                }
                long credits = Math.Max(5, power / 100);
                c.wallet.Add(ResourceType.AllianceCredits, credits);
                AddContribution(credits);
                AddReport("reinforce", "alliance.report.reinforce", true, credits);
                back++;
            }
            return back;
        }

        // ------------------------------------------------------------------ rally

        public bool RallyActive => State.hasRally && !State.rally.resolved;

        public AllianceResult StartRally(string targetNodeId)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.StartRally)) return AllianceResult.NoPermission;
            if (RallyActive) return AllianceResult.AlreadyRunning;
            WorldNode node = WorldMap.Get(targetNodeId);
            if (node == null || !node.IsFightable) return AllianceResult.InvalidTarget;
            State.rally = new RallyData { rallyId = Guid.NewGuid().ToString("N"), targetNodeId = targetNodeId, leaderId = "player", startUtc = Now, joinEndUtc = Now + RallyJoinSeconds };
            State.hasRally = true;
            Changed();
            return AllianceResult.Success;
        }

        public AllianceResult JoinRally(IList<TroopStackData> army)
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!RallyActive || Now >= State.rally.joinEndUtc) return AllianceResult.NotAvailable;
            AllianceResult r = TakeTroops(army, out List<TroopStackData> taken);
            if (r != AllianceResult.Success) return r;
            Merge(State.rally.joined, taken);
            Changed();
            return AllianceResult.Success;
        }

        /// <summary>Resolves a rally whose join window is over (also after an offline break). Returns true when one was fought.</summary>
        private bool ProcessRally()
        {
            if (!RallyActive || Now < State.rally.joinEndUtc) return false;
            RallyData rally = State.rally;
            rally.resolved = true; // marked first: a rally is fought exactly once
            WorldNode node = WorldMap.Get(rally.targetNodeId);
            if (node == null) { foreach (TroopStackData t in rally.joined) c.changeTroops(t.troopId, t.count); return false; }

            var player = new List<CombatGroup>();
            var owners = new Dictionary<string, (string troopId, bool garrison)>();
            void AddGroup(TroopStackData stack, bool garrison)
            {
                TroopDefinition d = TroopCatalog.Get(stack.troopId);
                if (d == null || stack.count <= 0) return;
                CombatGroup g = CombatGroup.FromTroop(d, stack.count, SquadService.DefaultRow(d.branch));
                g.id = stack.troopId + (garrison ? "_g" : "");
                ResearchEffects.Apply(g, d, c.research);
                player.Add(g);
                owners[g.id] = (stack.troopId, garrison);
            }
            foreach (TroopStackData t in rally.joined) AddGroup(t, false);
            foreach (TroopStackData t in State.garrison) AddGroup(t, true);

            // Simulated members bring a force that follows their power.
            TroopDefinition simTroop = TroopCatalog.Get("assault_infantry_t2");
            foreach (AllianceMemberData m in State.members)
            {
                if (m.isPlayer) continue;
                long count = Math.Max(20, Math.Min(400, m.power / 50));
                CombatGroup g = CombatGroup.FromTroop(simTroop, count, CombatRow.Front);
                g.id = "sim_" + m.memberId;
                player.Add(g);
            }

            int level = node.level + 5;
            var composition = WorldMap.Defenders(node);
            for (int i = 0; i < composition.Count; i++)
                composition[i] = new KeyValuePair<ZombieKind, long>(composition[i].Key, composition[i].Value * (State.members.Count / 2 + 1));
            List<CombatGroup> zombies = StageCatalog.BuildZombies(composition, level);
            CombatResult result = CombatEngine.Run(player, zombies, Math.Abs(rally.rallyId.GetHashCode() % 100000));
            rally.victory = result.victory;

            foreach (CombatGroup g in player)
            {
                if (!owners.TryGetValue(g.id, out var owner)) continue;
                long lost = g.Lost;
                if (lost > 0) c.injure(owner.troopId, lost);
                if (owner.garrison)
                {
                    TroopStackData stay = State.garrison.Find(s => s.troopId == owner.troopId);
                    if (stay != null) stay.count = Math.Max(0, stay.count - lost);
                }
                else c.changeTroops(owner.troopId, Math.Max(0, g.Alive));
            }
            State.garrison.RemoveAll(s => s.count <= 0);

            long loot = 0;
            if (result.victory && Total(rally.joined) > 0)
            {
                foreach (KeyValuePair<ResourceType, long> reward in WorldMap.Loot(node)) loot += c.wallet.Add(reward.Key, reward.Value * 3);
                AddContribution(200);
            }
            AddReport("rally", "alliance.report.rally", result.victory, loot);
            return true;
        }

        // ------------------------------------------------------------------ Titan Hunt

        public bool TitanActive => State.titan.active && !State.titan.defeated && Now < State.titan.endUtc;
        public int TitanAttemptsLeft => State.titan.attemptsDay == Today ? Math.Max(0, TitanAttemptsPerDay - State.titan.attemptsUsed) : TitanAttemptsPerDay;

        public AllianceResult StartTitanHunt()
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!PlayerCan(AllianceAction.StartTitanHunt)) return AllianceResult.NoPermission;
            if (TitanActive) return AllianceResult.AlreadyRunning;
            if (CanClaimTitan) return AllianceResult.NothingToDo; // claim the last reward first
            State.titanHunts++;
            int level = 1 + State.titanHunts / 2;
            AllianceBossDefinition boss = AllianceBossCatalog.BossForWeek(Now);
            long hp = (long)(TitanHpPerLevel * level * boss.hpScale);
            State.titan = new TitanHuntData
            {
                active = true, huntNumber = State.titanHunts, level = level, maxHp = hp, hp = hp,
                startUtc = Now, endUtc = Now + TitanHours * 3600L, lastSimUtc = Now, bossId = boss.id
            };
            Changed();
            return AllianceResult.Success;
        }

        public long TitanDamage(string memberId) => State.titan.damage.Find(d => d.memberId == memberId)?.damage ?? 0;

        private void AddTitanDamage(string memberId, long damage)
        {
            TitanDamageData d = State.titan.damage.Find(x => x.memberId == memberId);
            if (d == null) { d = new TitanDamageData { memberId = memberId }; State.titan.damage.Add(d); }
            d.damage += damage;
        }

        public AllianceResult AttackTitan(out BattleReportData report)
        {
            report = null;
            if (!Joined) return AllianceResult.NotInAlliance;
            ProcessTitan();
            if (!TitanActive) return AllianceResult.NotAvailable;
            if (State.titan.attemptsDay != Today) { State.titan.attemptsDay = Today; State.titan.attemptsUsed = 0; }
            if (State.titan.attemptsUsed >= TitanAttemptsPerDay) return AllianceResult.DailyLimit;

            CombatGroup titan = CombatGroup.FromZombie(ZombieKind.TitanBoss, 1, State.titan.level);
            titan.hpPerUnit = TitanPlayerHp * State.titan.level;
            titan.totalHp = titan.hpPerUnit; // too tough to fall in one fight: every attempt only chips away at the shared pool
            BattleBlockReason reason = c.battles.FightCustom("titan", TitanEnergyCost, 7000 + State.titan.huntNumber, new List<CombatGroup> { titan }, new List<ResourceAmount>(), out report);
            if (reason != BattleBlockReason.None) return AllianceResult.NoEnergyOrSquad;

            State.titan.attemptsUsed++;
            long damage = Math.Min(State.titan.hp, Math.Max(0, report.damageDealt));
            State.titan.hp -= damage;
            AddTitanDamage("player", damage);
            AddContribution(damage / 1000 + 1);
            if (State.titan.hp <= 0) Defeat();
            Changed();
            return AllianceResult.Success;
        }

        private void Defeat()
        {
            State.titan.defeated = true;
            State.titan.active = false;
            AddReport("titan", "alliance.report.titan.won", true, State.titan.level);
        }

        /// <summary>Simulated members hit the Titan every hour; an unfinished hunt fails when its time is over.</summary>
        private bool ProcessTitan()
        {
            TitanHuntData t = State.titan;
            if (!t.active || t.defeated) return false;
            long until = Math.Min(Now, t.endUtc);
            long hours = (until - t.lastSimUtc) / 3600;
            if (hours > 0)
            {
                t.lastSimUtc += hours * 3600;
                foreach (AllianceMemberData m in State.members)
                {
                    if (m.isPlayer || t.hp <= 0) continue;
                    long damage = Math.Min(t.hp, hours * (m.power / 10));
                    t.hp -= damage;
                    AddTitanDamage(m.memberId, damage);
                }
                if (t.hp <= 0) { Defeat(); return true; }
            }
            if (Now >= t.endUtc)
            {
                t.active = false;
                AddReport("titan", "alliance.report.titan.failed", false, t.level);
                return true;
            }
            return hours > 0;
        }

        public bool CanClaimTitan => State.titan.defeated && !State.titan.rewardClaimed && TitanDamage("player") > 0;

        public List<ResourceAmount> TitanRewards()
        {
            int level = State.titan.level;
            var rewards = new List<ResourceAmount>
            {
                new ResourceAmount { type = ResourceType.Gold, amount = 5000L * level },
                new ResourceAmount { type = ResourceType.Gold, amount = 50 }
            };
            long best = 0;
            foreach (TitanDamageData d in State.titan.damage) best = Math.Max(best, d.damage);
            if (TitanDamage("player") >= best) rewards.Add(new ResourceAmount { type = ResourceType.Gold, amount = 100 });
            return rewards;
        }

        public AllianceResult ClaimTitan()
        {
            if (!CanClaimTitan) return AllianceResult.NothingToDo;
            List<ResourceAmount> rewards = TitanRewards();
            if (!c.tracker.CanReceive(rewards)) return AllianceResult.NoRoom;
            State.titan.rewardClaimed = true; // recorded before paying
            c.tracker.Grant(rewards);
            Changed();
            return AllianceResult.Success;
        }

        // ------------------------------------------------------------------ competition

        private static readonly string[] RivalNames = { "Ashen Wolves", "Crimson Tide", "Steel Phantoms", "Night Harvest", "Last Bastion" };

        private long RivalScore(int index, double weekFraction) =>
            (long)((6000 + index * 1700 + (State.simSeed + index * 13) % 900) * 7 * weekFraction);

        private long OurScore(double weekFraction)
        {
            long score = Player?.weeklyContribution ?? 0;
            foreach (AllianceMemberData m in State.members) if (!m.isPlayer) score += (long)(m.power / 200.0 * 7 * weekFraction);
            return score;
        }

        public struct Standing
        {
            public string name;
            public long score;
            public bool ours;
        }

        /// <summary>This week's simulated standings, best first.</summary>
        public List<Standing> Standings()
        {
            double fraction = ((Now / (double)ProgressTracker.SecondsPerDay + 3.0) % 7.0) / 7.0;
            return BuildStandings(fraction, OurScore(fraction));
        }

        private List<Standing> BuildStandings(double fraction, long ourScore)
        {
            var list = new List<Standing> { new Standing { name = State.name, score = ourScore, ours = true } };
            for (int i = 0; i < RivalNames.Length; i++) list.Add(new Standing { name = RivalNames[i], score = RivalScore(i, fraction) });
            list.Sort((a, b) => b.score.CompareTo(a.score));
            return list;
        }

        public int Rank(List<Standing> standings) => standings.FindIndex(s => s.ours) + 1;

        public bool CanClaimCompetition => Joined && State.previousWeek >= 0 && State.competitionClaimedWeek != State.previousWeek;

        public static List<ResourceAmount> CompetitionRewards(int rank)
        {
            long diamonds = rank == 1 ? 100 : rank == 2 ? 60 : rank == 3 ? 30 : 10;
            return new List<ResourceAmount> { new ResourceAmount { type = ResourceType.Gold, amount = diamonds }, new ResourceAmount { type = ResourceType.AllianceCredits, amount = diamonds * 5 } };
        }

        public int PreviousRank => State.previousWeek < 0 ? 0 : Rank(BuildStandings(1.0, State.previousWeekScore));

        public AllianceResult ClaimCompetition()
        {
            if (!Joined) return AllianceResult.NotInAlliance;
            if (!CanClaimCompetition) return AllianceResult.NothingToDo;
            List<ResourceAmount> rewards = CompetitionRewards(PreviousRank);
            if (!c.tracker.CanReceive(rewards)) return AllianceResult.NoRoom;
            State.competitionClaimedWeek = State.previousWeek; // recorded before paying
            c.tracker.Grant(rewards);
            Changed();
            return AllianceResult.Success;
        }

        private void RollWeek()
        {
            if (State.competitionWeek == Week) return;
            // The weeks that have passed are closed with the final standing; only the most recent one can be claimed.
            State.previousWeek = State.competitionWeek;
            State.previousWeekScore = OurScore(1.0);
            State.competitionWeek = Week;
            foreach (AllianceMemberData m in State.members) m.weeklyContribution = 0;
        }

        // ------------------------------------------------------------------ time

        /// <summary>Advances everything that runs on time: aid, reinforcements, rally, Titan Hunt and the weekly competition. Safe to call often.</summary>
        public void Process()
        {
            if (!Joined) return;
            RollWeek();
            bool changed = ProcessAid() > 0;
            changed |= ProcessReinforcements() > 0;
            changed |= ProcessRally();
            changed |= ProcessTitan();
            if (Player != null) Player.power = c.data.combatPower;
            if (changed) Changed();
        }
    }
}
