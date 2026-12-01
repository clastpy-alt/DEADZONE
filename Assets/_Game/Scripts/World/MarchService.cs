using System;
using Deadzone.Progress;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.World
{
    public enum MarchBlockReason
    {
        None, UnknownNode, NotVisible, NotAvailable, NoTroops, NotEnoughTroops, TooManyMarches, AlreadyTargeted, UnknownTroop, NotActive
    }

    /// <summary>
    /// Army dispatch on the world map: travel, gathering or fighting, and the return trip. Troops leave the stock while away.
    /// Rewards are paid only when the army is home again. Time passes offline too: Process() settles every finished phase.
    /// </summary>
    public sealed class MarchService
    {
        public const int SecondsPerTileBase = 30;
        public const int MinTravelSeconds = 5;
        public const long GatherPerHourBase = 1500;
        public const int RespawnSeconds = 3600;
        public const int BossRespawnSeconds = 6 * 3600;
        public const int BossLootMultiplier = 3;
        public const string BossDropItemId = "general_speedup_1h";
        public const int MaxReports = BattleService.MaxReports;

        private readonly PlayerData data;
        private readonly TroopService troops;
        private readonly HospitalService hospital;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Func<int> maxMarches;
        private readonly Func<ResearchEffect, double> research;
        private readonly Action onChanged;

        /// <summary>DZ-012 option C: HQ level for the army command bonus on march troops (null = no bonus). Set by Game.</summary>
        public Func<int> HeadquartersLevel { get; set; }
        /// <summary>Set by Game so a Mutant Boss kill can hand out its guaranteed item drop.</summary>
        public Deadzone.Inventory.InventoryService Inventory { get; set; }

        public MarchService(PlayerData data, TroopService troops, HospitalService hospital, ResourceWallet wallet, IGameClock clock,
            Func<int> maxMarches, Func<ResearchEffect, double> researchMultiplier, Action onChanged)
        {
            this.data = data;
            this.troops = troops;
            this.hospital = hospital;
            this.wallet = wallet;
            this.clock = clock;
            this.maxMarches = maxMarches;
            this.research = researchMultiplier ?? (_ => 1.0);
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
        }

        private WorldProgressData World => data.world;
        public IReadOnlyList<MarchData> Marches => World.marches;
        public int ExploredRadius => World.exploredRadius;
        public int MaxMarches => Math.Max(1, maxMarches());

        // ------------------------------------------------------------------ node state

        public long GetRemaining(WorldNode node)
        {
            if (!node.IsGatherable) return 0;
            WorldNodeState state = World.nodes.Find(s => s.nodeId == node.id);
            if (state == null || state.remaining < 0) return node.capacity;
            if (state.remaining == 0 && state.respawnUtc <= clock.UtcNowSeconds) { state.remaining = node.capacity; }
            return state.remaining;
        }

        public bool IsCleared(WorldNode node)
        {
            WorldNodeState state = World.nodes.Find(s => s.nodeId == node.id);
            return state != null && state.respawnUtc > clock.UtcNowSeconds && node.IsFightable;
        }

        public bool IsTargeted(string nodeId) => World.marches.Exists(m => m.nodeId == nodeId);

        private WorldNodeState StateOf(WorldNode node)
        {
            WorldNodeState state = World.nodes.Find(s => s.nodeId == node.id);
            if (state == null) { state = new WorldNodeState { nodeId = node.id, remaining = node.IsGatherable ? node.capacity : -1 }; World.nodes.Add(state); }
            return state;
        }

        // ------------------------------------------------------------------ dispatch

        public long CarryCapacity(IEnumerable<TroopStackData> army)
        {
            double total = 0;
            foreach (TroopStackData s in army)
            {
                TroopDefinition d = TroopCatalog.Get(s.troopId);
                if (d != null) total += (double)d.carryCapacity * s.count;
            }
            return (long)(total * research(ResearchEffect.CarryCapacity));
        }

        public long TravelSeconds(WorldNode node, IEnumerable<TroopStackData> army)
        {
            float slowest = float.MaxValue;
            foreach (TroopStackData s in army)
            {
                TroopDefinition d = TroopCatalog.Get(s.troopId);
                if (d != null && s.count > 0) slowest = Math.Min(slowest, d.moveSpeed);
            }
            if (slowest == float.MaxValue || slowest <= 0) return MinTravelSeconds;
            double seconds = WorldMap.Distance(node.x, node.y) * SecondsPerTileBase / slowest / research(ResearchEffect.MarchSpeed);
            return Math.Max(MinTravelSeconds, (long)Math.Ceiling(seconds));
        }

        /// <summary>What a march would take: one-way travel, working time at a resource node, the whole round trip and the load it would bring home. Read-only.</summary>
        public readonly struct Estimate
        {
            public readonly long travelSeconds, workSeconds, totalSeconds, carried;
            public readonly bool gathers;
            public Estimate(long travel, long work, long carried, bool gathers)
            {
                travelSeconds = travel; workSeconds = work; totalSeconds = 2 * travel + work; this.carried = carried; this.gathers = gathers;
            }
        }

        /// <summary>
        /// Plans a march without starting it (used by the route preview): the numbers come from the same formulas Dispatch and Arrive use,
        /// so what the player is told is what happens. Nothing is taken from the stock and no state changes.
        /// </summary>
        public Estimate EstimateMarch(WorldNode node, IList<TroopStackData> army)
        {
            long travel = TravelSeconds(node, army);
            if (!node.IsGatherable) return new Estimate(travel, 0, 0, false);
            long carried = Math.Min(CarryCapacity(army), GetRemaining(node));
            return new Estimate(travel, GatherSeconds(node, carried), carried, true);
        }

        private long GatherSeconds(WorldNode node, long amount)
        {
            double perHour = GatherPerHourBase * (1 + node.level * 0.1) * research(ResearchEffect.GatherSpeed);
            return amount <= 0 ? 0 : (long)Math.Ceiling(amount / perHour * 3600.0);
        }

        public MarchBlockReason CanDispatch(string nodeId, IList<TroopStackData> army)
        {
            WorldNode node = WorldMap.Get(nodeId);
            if (node == null || node.kind == WorldNodeKind.PlayerBase) return MarchBlockReason.UnknownNode;
            if (!WorldMap.IsVisible(node.x, node.y, World.exploredRadius)) return MarchBlockReason.NotVisible;
            if (World.marches.Count >= MaxMarches) return MarchBlockReason.TooManyMarches;
            if (IsTargeted(nodeId)) return MarchBlockReason.AlreadyTargeted;
            if (node.IsGatherable ? GetRemaining(node) <= 0 : IsCleared(node)) return MarchBlockReason.NotAvailable;
            if (army == null || army.Count == 0) return MarchBlockReason.NoTroops;

            var seen = new HashSet<string>();
            long total = 0;
            foreach (TroopStackData s in army)
            {
                TroopDefinition d = TroopCatalog.Get(s?.troopId);
                if (d == null || s.count <= 0 || !seen.Add(s.troopId)) return MarchBlockReason.UnknownTroop;
                if (troops.GetCount(s.troopId) < s.count) return MarchBlockReason.NotEnoughTroops;
                total += s.count;
            }
            return total > 0 ? MarchBlockReason.None : MarchBlockReason.NoTroops;
        }

        public MarchBlockReason Dispatch(string nodeId, IList<TroopStackData> army, out MarchData march)
        {
            march = null;
            MarchBlockReason reason = CanDispatch(nodeId, army);
            if (reason != MarchBlockReason.None) return reason;

            WorldNode node = WorldMap.Get(nodeId);
            var copy = new List<TroopStackData>();
            foreach (TroopStackData s in army) copy.Add(new TroopStackData { troopId = s.troopId, count = s.count });
            foreach (TroopStackData s in copy) troops.AddTroops(s.troopId, -s.count);

            long now = clock.UtcNowSeconds;
            long travel = TravelSeconds(node, copy);
            march = new MarchData
            {
                marchId = Guid.NewGuid().ToString("N"), nodeId = nodeId, troops = copy, phase = MarchPhase.Outbound,
                startUtc = now, arriveUtc = now + travel, workEndUtc = now + travel, returnUtc = now + 2 * travel
            };
            World.marches.Add(march);
            GameStats.Add(StatKeys.MarchesSent, 1);
            Changed();
            return MarchBlockReason.None;
        }

        /// <summary>Turns an outbound army around; it returns after the time it has already travelled.</summary>
        public bool Recall(string marchId)
        {
            MarchData m = World.marches.Find(x => x.marchId == marchId);
            if (m == null || m.phase != MarchPhase.Outbound) return false;
            long now = clock.UtcNowSeconds;
            m.phase = MarchPhase.Returning;
            m.returnUtc = now + Math.Max(1, now - m.startUtc);
            Changed();
            return true;
        }

        // ------------------------------------------------------------------ time

        /// <summary>Settles every phase whose time is up (also after loading a save). Returns how many marches changed state.</summary>
        public int Process()
        {
            long now = clock.UtcNowSeconds;
            int changes = 0;
            for (int i = World.marches.Count - 1; i >= 0; i--)
            {
                MarchData m = World.marches[i];
                bool progressed = true;
                while (progressed)
                {
                    progressed = false;
                    if (m.phase == MarchPhase.Outbound && m.arriveUtc <= now) { Arrive(m); progressed = true; changes++; }
                    else if (m.phase == MarchPhase.Working && m.workEndUtc <= now) { m.phase = MarchPhase.Returning; progressed = true; changes++; }
                    else if (m.phase == MarchPhase.Returning && m.returnUtc <= now) { GoHome(m); World.marches.Remove(m); changes++; break; }
                }
            }
            if (changes > 0) Changed();
            return changes;
        }

        /// <summary>Shortens a running march by up to its remaining time (speed-up items / general speed-ups).</summary>
        public bool ApplySpeedup(string marchId, long seconds)
        {
            MarchData m = World.marches.Find(x => x.marchId == marchId);
            if (m == null || seconds <= 0) return false;
            long remaining = RemainingSeconds(m);
            if (remaining <= 0) return false;
            long shift = Math.Min(seconds, remaining);
            long now = clock.UtcNowSeconds;
            m.arriveUtc = Math.Max(now, m.arriveUtc - shift);
            if (m.workEndUtc > 0) m.workEndUtc = Math.Max(m.arriveUtc, m.workEndUtc - shift);
            if (m.returnUtc > 0) m.returnUtc = Math.Max(Math.Max(m.arriveUtc, m.workEndUtc), m.returnUtc - shift);
            Process();
            Changed();
            return true;
        }

        /// <summary>The march with the most time left (general speed-ups use it when no target is chosen).</summary>
        public MarchData LongestMarch()
        {
            MarchData best = null;
            long bestRemaining = 0;
            foreach (MarchData m in World.marches)
            {
                long remaining = RemainingSeconds(m);
                if (remaining > bestRemaining) { bestRemaining = remaining; best = m; }
            }
            return best;
        }

        public long RemainingSeconds(MarchData m)
        {
            long end = m.phase == MarchPhase.Outbound ? m.arriveUtc : m.phase == MarchPhase.Working ? m.workEndUtc : m.returnUtc;
            return Math.Max(0, end - clock.UtcNowSeconds);
        }

        private void Arrive(MarchData m)
        {
            WorldNode node = WorldMap.Get(m.nodeId);
            long travel = m.arriveUtc - m.startUtc;
            if (node == null) { m.phase = MarchPhase.Returning; m.returnUtc = m.arriveUtc + travel; return; }

            if (node.IsGatherable)
            {
                WorldNodeState state = StateOf(node);
                long available = GetRemaining(node);
                long amount = Math.Min(CarryCapacity(m.troops), available);
                state.remaining = available - amount;
                if (state.remaining == 0) state.respawnUtc = m.arriveUtc + RespawnSeconds * 2;
                long duration = GatherSeconds(node, amount);
                m.gatherType = node.resource;
                m.gatherAmount = amount;
                m.phase = MarchPhase.Working;
                m.workEndUtc = m.arriveUtc + duration;
                m.returnUtc = m.workEndUtc + travel;
                return;
            }

            Fight(m, node);
            m.workEndUtc = m.arriveUtc;
            m.returnUtc = m.arriveUtc + travel;
            m.phase = MarchPhase.Returning;
        }

        private void Fight(MarchData m, WorldNode node)
        {
            var player = new List<CombatGroup>();
            int hq = HeadquartersLevel?.Invoke() ?? 0;
            double commandAttack = Buildings.HeadquartersProgression.CommandAttackScale(hq);
            double commandDefense = Buildings.HeadquartersProgression.CommandDefenseScale(hq);
            foreach (TroopStackData s in m.troops)
            {
                TroopDefinition d = TroopCatalog.Get(s.troopId);
                CombatGroup g = CombatGroup.FromTroop(d, s.count, SquadService.DefaultRow(d.branch), commandAttack, commandDefense);
                ResearchEffects.Apply(g, d, research);
                player.Add(g);
            }
            List<CombatGroup> zombies = StageCatalog.BuildZombies(WorldMap.Defenders(node), node.level);
            int seed = node.x * 7919 + node.y * 104729 + data.combat.battlesWon * 31 + data.combat.battlesLost * 17 + World.marches.Count;
            CombatResult result = CombatEngine.Run(player, zombies, seed);

            var report = new BattleReportData
            {
                reportId = Guid.NewGuid().ToString("N"), title = "map:" + WorldMap.Coordinates(node), utc = m.arriveUtc, victory = result.victory, rounds = result.rounds,
                damageDealt = (long)result.totalDamageDealt, damageTaken = (long)result.totalDamageTaken
            };
            report.frontFellRound = BattleAdvisor.FrontFellRound(result.groups, result.timeline);
            foreach (CombatGroupReport g in result.groups)
                report.lines.Add(new BattleReportLine { nameKey = g.nameKey, side = g.side, isHero = g.isHero, isStructure = g.isStructure, row = (int)g.row, initial = g.initialCount, lost = g.lost, damage = (long)g.damageDealt });

            foreach (CombatGroup g in player)
            {
                long lost = g.Lost;
                if (lost <= 0) continue;
                long injured = hospital.ReceiveCasualties(g.id, lost);
                m.troops.Find(s => s.troopId == g.id).count -= lost;
                report.casualties.Add(new TroopStackData { troopId = g.id, count = lost });
                if (injured > 0) report.injured.Add(new TroopStackData { troopId = g.id, count = injured });
            }
            m.troops.RemoveAll(s => s.count <= 0);

            long killed = 0;
            foreach (CombatGroup z in zombies) killed += z.Lost;
            GameStats.Add(StatKeys.ZombiesKilled, killed);
            if (result.victory) GameStats.Add(StatKeys.BattlesWon, 1);

            m.fought = true;
            m.victory = result.victory;
            m.reportId = report.reportId;
            if (result.victory)
            {
                WorldNodeState state = StateOf(node);
                // Roadmap #6: the Mutant Boss is a world-event target: longer respawn, richer loot, guaranteed speed-up.
                bool boss = node.kind == WorldNodeKind.MutantBoss;
                state.respawnUtc = m.arriveUtc + (boss ? BossRespawnSeconds : RespawnSeconds);
                double bonus = research(ResearchEffect.RewardBonus) * (boss ? BossLootMultiplier : 1);
                foreach (KeyValuePair<ResourceType, long> loot in WorldMap.Loot(node))
                    m.loot.Add(new ResourceAmount { type = loot.Key, amount = (long)(loot.Value * bonus) });
                if (boss) Inventory?.Add(BossDropItemId, 1);
                report.rewards.AddRange(m.loot.ConvertAll(l => new ResourceAmount { type = l.type, amount = l.amount }));
            }
            data.battleReports.Insert(0, report);
            if (data.battleReports.Count > MaxReports) data.battleReports.RemoveRange(MaxReports, data.battleReports.Count - MaxReports);
            if (result.victory) data.combat.battlesWon++; else data.combat.battlesLost++;
        }

        private void GoHome(MarchData m)
        {
            foreach (TroopStackData s in m.troops) troops.AddTroops(s.troopId, s.count);
            if (m.gatherAmount > 0) { long gathered = wallet.Add(m.gatherType, m.gatherAmount); GameStats.Add(StatKeys.ResourcesGathered, gathered); }
            foreach (ResourceAmount loot in m.loot) wallet.Add(loot.type, loot.amount);
            bool success = m.gatherAmount > 0 || (m.fought && m.victory);
            if (success) World.exploredRadius = Math.Min(WorldMap.MaxRadius, World.exploredRadius + 1);
            troops.NotifyChanged();
        }

        private void Changed() => onChanged?.Invoke();
    }
}
