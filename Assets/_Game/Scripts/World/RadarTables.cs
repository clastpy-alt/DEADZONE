using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deadzone.World
{
    [Serializable]
    public sealed class RadarEnemyDef
    {
        public string zombie;
        public long baseCount;
        public long perDifficulty;
    }

    [Serializable]
    public sealed class RadarRewardDef
    {
        public string resource;
        public long perDifficulty;
    }

    [Serializable]
    public sealed class RadarMissionDef
    {
        public string kind;
        public List<RadarEnemyDef> enemies = new List<RadarEnemyDef>();
        public List<RadarRewardDef> rewards = new List<RadarRewardDef>();
    }

    /// <summary>Radar enemies and reward tables as data (Resources/RadarTables.json). A kind missing from the file falls back to the built-in values.</summary>
    [Serializable]
    public sealed class RadarTables
    {
        public const string ResourcesName = "RadarTables";

        public int zombieLevelPerDifficulty = 2;
        public List<RadarMissionDef> missions = new List<RadarMissionDef>();

        public static RadarTables Parse(string json)
        {
            RadarTables tables = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<RadarTables>(json);
            if (tables == null) tables = new RadarTables();
            if (tables.zombieLevelPerDifficulty < 1) tables.zombieLevelPerDifficulty = 2;
            tables.missions.RemoveAll(m => m == null || string.IsNullOrEmpty(m.kind) || !Enum.TryParse(m.kind, out RadarMissionKind _));
            return tables;
        }

        public static RadarTables Load()
        {
            var asset = Resources.Load<TextAsset>(ResourcesName);
            return Parse(asset != null ? asset.text : null);
        }

        public RadarMissionDef Get(RadarMissionKind kind) => missions.Find(m => m.kind == kind.ToString());
    }
}
