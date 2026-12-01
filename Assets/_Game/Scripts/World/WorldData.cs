using System;
using System.Collections.Generic;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.World
{
    /// <summary>Explicit values: never renumber.</summary>
    public enum WorldNodeKind
    {
        PlayerBase = 0, ResourceNode = 1, Forest = 2, OilField = 3, AbandonedCity = 4, AbandonedHospital = 5, MilitaryCamp = 6,
        Laboratory = 7, ZombieHorde = 8, MutantBoss = 9, StrategicLocation = 10
    }

    /// <summary>Fixed definition of one map location (generated deterministically, never saved).</summary>
    public sealed class WorldNode
    {
        public string id;
        public WorldNodeKind kind;
        public int x, y;
        public int level;
        public ResourceType resource;
        public long capacity;   // resource nodes: total amount
        public bool IsGatherable => kind == WorldNodeKind.ResourceNode || kind == WorldNodeKind.Forest || kind == WorldNodeKind.OilField;
        public bool IsFightable => !IsGatherable && kind != WorldNodeKind.PlayerBase;
    }

    /// <summary>Saved state of a node that has been touched (remaining resources or a respawn timer).</summary>
    [Serializable]
    public sealed class WorldNodeState
    {
        public string nodeId;
        public long remaining = -1;
        public long respawnUtc;
    }

    public enum MarchPhase { Outbound = 0, Working = 1, Returning = 2 }

    /// <summary>One army on the map. Its troops are taken from the stock while it is away.</summary>
    [Serializable]
    public sealed class MarchData
    {
        public string marchId;
        public string nodeId;
        public List<TroopStackData> troops = new List<TroopStackData>();
        public MarchPhase phase;
        public long startUtc;
        public long arriveUtc;
        public long workEndUtc;
        public long returnUtc;
        public ResourceType gatherType;
        public long gatherAmount;
        public bool fought;
        public bool victory;
        public List<ResourceAmount> loot = new List<ResourceAmount>();
        public string reportId;
    }

    [Serializable]
    public sealed class RadarMissionData
    {
        public string missionId;
        public int kind;          // RadarMissionKind
        public int difficulty;    // 1..5
        public bool done;
    }

    [Serializable]
    public sealed class ResearchLevelData
    {
        public string techId;
        public int level;
    }

    [Serializable]
    public sealed class ResearchJobData
    {
        public string techId;
        public int targetLevel;
        public long startUtc;
        public long endUtc;
        public List<ResourceAmount> paid = new List<ResourceAmount>();
    }

    /// <summary>WM.03 bookmark: a named large-world coordinate, saved with the player.</summary>
    [Serializable]
    public sealed class WorldBookmarkData
    {
        public string name;
        public int x;
        public int y;
    }

    /// <summary>WM.07 strategic objective: one capturable point per biome.</summary>
    [Serializable]
    public sealed class WorldObjectiveData
    {
        public string objectiveId;
        public int x;
        public int y;
        public string owner = "";
        public long progress;
        public long required;
    }

    /// <summary>WM.06 scout report: target intel becomes readable at <see cref="arriveUtc"/>.</summary>
    [Serializable]
    public sealed class WorldScoutReportData
    {
        public string entityId;
        public int x;
        public int y;
        public int kind;
        public int level;
        public int resource;
        public long amount;
        public long arriveUtc;
    }

    /// <summary>WM.04: one army travelling to a large-world entity and back.</summary>
    [Serializable]
    public sealed class WorldMissionData
    {
        public string missionId;
        public string entityId;
        public int targetX;
        public int targetY;
        public int phase;              // 0 outbound, 1 working, 2 returning
        public long startUtc;
        public long arriveUtc;
        public long workEndUtc;
        public long returnUtc;
        public List<TroopStackData> troops = new List<TroopStackData>();
        public int resource;           // ResourceType
        public long amount;
        public bool isCombat;
        public bool victory;
        public int entityKind;
        public int level;
    }

    /// <summary>Save-version-9 world progress.</summary>
    [Serializable]
    public sealed class WorldProgressData
    {
        public int exploredRadius = WorldMap.StartRadius;
        public List<WorldNodeState> nodes = new List<WorldNodeState>();
        public List<MarchData> marches = new List<MarchData>();
        public List<RadarMissionData> radarMissions = new List<RadarMissionData>();
        public long radarRefreshUtc;
        public int radarMissionsDone;
        public List<ResearchLevelData> research = new List<ResearchLevelData>();
        /// <summary>WM.07 strategic objectives (created deterministically, progress saved).</summary>
        public List<WorldObjectiveData> objectives = new List<WorldObjectiveData>();
        /// <summary>WM.06 shield timestamp, scout reports and base tile on the large world.</summary>
        public long shieldUntilUtc;
        public List<WorldScoutReportData> scouts = new List<WorldScoutReportData>();
        public int baseX = -1;
        public int baseY = -1;
        public long lastRelocateUtc;
        /// <summary>WM.04 large-world missions; old saves load as null and are sanitized on first use.</summary>
        public List<WorldMissionData> missions = new List<WorldMissionData>();
        /// <summary>WM.03 bookmarks; old saves load as null and are sanitized on first use.</summary>
        public List<WorldBookmarkData> bookmarks = new List<WorldBookmarkData>();
        public ResearchJobData researchJob;
        public bool hasResearchJob;
        /// <summary>Research queue (2026-12-01 spec): paid entries that start when the active slot frees up.</summary>
        public List<ResearchJobData> researchQueue = new List<ResearchJobData>();
        /// <summary>Save version 15: fuel runs, the base threat they cause and the vehicle parts.</summary>
        public FuelRunProgressData fuelRun = new FuelRunProgressData();
    }
}
