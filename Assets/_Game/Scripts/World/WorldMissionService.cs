using System;
using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.SaveSystem;
using Deadzone.Combat;
using Deadzone.Troops;
using UnityEngine;

namespace Deadzone.World
{
    public enum WorldMissionPhase { Outbound = 0, Working = 1, Returning = 2 }

    public enum WorldDispatchBlockReason { None, UnknownEntity, NoArmy, NoRoom, AlreadyTargeted }

    /// <summary>
    /// WM.04 large-world missions: travel to a resource entity, gather for a while, return home with the load.
    /// Persistent (UTC timestamps), safe over restarts and offline time. Combat missions arrive with WM.05.
    /// </summary>
    public sealed class WorldMissionService
    {
        public const int MaxMissions = 2;
        public const int SecondsPerTileBase = 30;
        public const int MinTravelSeconds = 5;
        public const int GatherSecondsBase = 60;

        private readonly PlayerData data;
        private readonly ResourceWallet wallet;
        private readonly IGameClock clock;
        private readonly Action onChanged;

        public WorldMissionService(PlayerData data, ResourceWallet wallet, IGameClock clock, Action onChanged)
        {
            this.data = data;
            this.wallet = wallet;
            this.clock = clock;
            this.onChanged = onChanged;
            if (data.world == null) data.world = new WorldProgressData();
            Sanitize();
        }

        private WorldProgressData World => data.world;
        public IReadOnlyList<WorldMissionData> Missions => World.missions;
        public static Vector2 Home => WorldSettings.WorldCenter;

        public long RemainingSeconds(WorldMissionData mission)
        {
            long end = mission.phase == (int)WorldMissionPhase.Outbound ? mission.arriveUtc
                : mission.phase == (int)WorldMissionPhase.Working ? mission.workEndUtc : mission.returnUtc;
            return Math.Max(0, end - clock.UtcNowSeconds);
        }

        public long TravelSeconds(WorldEntity entity, IList<TroopStackData> army)
        {
            float slowest = float.MaxValue;
            foreach (TroopStackData stack in army)
            {
                TroopDefinition definition = TroopCatalog.Get(stack.troopId);
                if (definition != null && stack.count > 0) slowest = Math.Min(slowest, definition.moveSpeed);
            }
            if (slowest == float.MaxValue || slowest <= 0f) slowest = 1f;
            int distance = Mathf.Abs(entity.x - (int)Home.x) + Mathf.Abs(entity.y - (int)Home.y);
            return Math.Max(MinTravelSeconds, (long)Math.Ceiling(distance * SecondsPerTileBase / slowest));
        }

        public long CarryCapacity(IList<TroopStackData> army)
        {
            double total = 0;
            foreach (TroopStackData stack in army)
            {
                TroopDefinition definition = TroopCatalog.Get(stack.troopId);
                if (definition != null) total += (double)definition.carryCapacity * stack.count;
            }
            return (long)total;
        }

        public WorldDispatchBlockReason Dispatch(WorldEntity entity, IList<TroopStackData> army, out WorldMissionData mission)
        {
            mission = null;
            if (entity == null) return WorldDispatchBlockReason.UnknownEntity;
            if (entity.kind == WorldEntityKind.WorldBoss && World.missions.Count > 0) return WorldDispatchBlockReason.NoRoom; // boss needs a free slot
            if (army == null || army.Count == 0) return WorldDispatchBlockReason.NoArmy;
            if (World.missions.Exists(m => m.entityId == entity.id)) return WorldDispatchBlockReason.AlreadyTargeted;
            if (World.missions.Count >= MaxMissions) return WorldDispatchBlockReason.NoRoom;

            long travel = TravelSeconds(entity, army);
            long now = clock.UtcNowSeconds;
            long capacity = CarryCapacity(army);
            bool isCombat = entity.kind != WorldEntityKind.ResourceNode;
            long amount = isCombat ? WorldEntityCombat.LootFor(entity) : Math.Min(capacity, entity.amount);
            mission = new WorldMissionData
            {
                missionId = Guid.NewGuid().ToString("N"),
                entityId = entity.id,
                targetX = entity.x,
                targetY = entity.y,
                phase = (int)WorldMissionPhase.Outbound,
                isCombat = isCombat,
                entityKind = (int)entity.kind,
                level = entity.level,
                startUtc = now,
                arriveUtc = now + travel,
                workEndUtc = now + travel + GatherSeconds(entity.amount),
                returnUtc = now + travel + GatherSeconds(entity.amount) + travel,
                troops = new List<TroopStackData>(),
                resource = isCombat ? (int)ResourceType.Steel : (int)entity.resource,
                amount = amount
            };
            foreach (TroopStackData stack in army) mission.troops.Add(new TroopStackData { troopId = stack.troopId, count = stack.count });
            World.missions.Add(mission);
            onChanged?.Invoke();
            return WorldDispatchBlockReason.None;
        }

        /// <summary>Advances every mission whose phase ended (also after loading a save). Returns settled count.</summary>
        public int Process()
        {
            long now = clock.UtcNowSeconds;
            int changes = 0;
            for (int i = World.missions.Count - 1; i >= 0; i--)
            {
                WorldMissionData mission = World.missions[i];
                bool progressed = true;
                while (progressed)
                {
                    progressed = false;
                    if (mission.phase == (int)WorldMissionPhase.Outbound && mission.arriveUtc <= now)
                    {
                        mission.phase = (int)WorldMissionPhase.Working;
                        progressed = true;
                        changes++;
                    }
                    else if (mission.phase == (int)WorldMissionPhase.Working && mission.workEndUtc <= now)
                    {
                        if (mission.isCombat) ResolveCombat(mission);
                        mission.phase = (int)WorldMissionPhase.Returning;
                        progressed = true;
                        changes++;
                    }
                    else if (mission.phase == (int)WorldMissionPhase.Returning && mission.returnUtc <= now)
                    {
                        Deliver(mission);
                        World.missions.RemoveAt(i);
                        changes++;
                        break;
                    }
                }
            }
            if (changes > 0) onChanged?.Invoke();
            return changes;
        }

        /// <summary>Removes a mission and returns nothing (recall keeps the army; there is no troop loss in WM.04).</summary>
        public bool Recall(string missionId)
        {
            int index = World.missions.FindIndex(m => m.missionId == missionId);
            if (index < 0) return false;
            World.missions.RemoveAt(index);
            onChanged?.Invoke();
            return true;
        }

        private void ResolveCombat(WorldMissionData mission)
        {
            var entity = new WorldEntity { id = mission.entityId, x = mission.targetX, y = mission.targetY,
                level = Mathf.Max(1, mission.level), kind = (WorldEntityKind)mission.entityKind,
                biome = WorldRegions.BiomeAt(mission.targetX, mission.targetY) };
            int seed = mission.targetX * 7919 ^ mission.targetY * 104729;
            CombatResult result = WorldEntityCombat.Resolve(entity, mission.troops, seed);
            mission.victory = result.victory;
            if (!result.victory) mission.amount = 0;
        }

        private void Deliver(WorldMissionData mission)
        {
            if (mission.amount <= 0) return;
            wallet.Add((ResourceType)mission.resource, mission.amount);
        }

        private static long GatherSeconds(long entityAmount) => GatherSecondsBase + Math.Min(240, entityAmount / 20);

        private void Sanitize()
        {
            if (World.missions == null) World.missions = new List<WorldMissionData>();
            World.missions.RemoveAll(m => m == null || string.IsNullOrEmpty(m.missionId) || m.amount < 0
                || m.phase < 0 || m.phase > 2 || !WorldGrid.InBounds(m.targetX, m.targetY));
        }
    }
}
