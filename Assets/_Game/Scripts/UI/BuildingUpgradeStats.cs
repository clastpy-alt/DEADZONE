using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Troops;

namespace Deadzone.UI
{
    // ======================================================================
    // BuildingUpgradeStats.cs
    // IBuildingUpgradeStats uygulamaları — tüm P1 binalar tek dosyada.
    // Her sınıf BuildingUpgradePanel'in istatistik karşılaştırma kartını ve
    // seviye tablosunu besler; ödeme/süre her zaman BuildingUpgradeService'ten gelir.
    // ======================================================================

    // ------------------------------------------------------------------ BARRACKS

    public sealed class BarracksUpgradeStats : IBuildingUpgradeStats
    {
        private static readonly string[] Columns = { "hq.col.level", "bi.stat.trainbatch", "bi.power", "hq.stat.time" };

        public string BuildingId => "barracks";
        public string TitleKey => "building.barracks";
        public string StatsTitleKey => "bi.stat.training";
        public int MaxLevel => 35;
        public IReadOnlyList<string> TableColumns => Columns;
        public int TableLevels => 35;
        public int DurationColumn => 3;

        public IReadOnlyList<BuildingStatRow> Compare(int level, int nextLevel)
        {
            BuildingLevelData now  = LevelData(level);
            BuildingLevelData next = LevelData(nextLevel);
            var rows = new List<BuildingStatRow>();
            if (now == null) return rows;
            rows.Add(new BuildingStatRow("bi.stat.trainbatch", BatchLimit(level), nextLevel > level ? (long?)BatchLimit(nextLevel) : null));
            rows.Add(new BuildingStatRow("bi.power", now.powerContribution, next?.powerContribution));
            return rows;
        }

        public long[] TableRow(int level)
        {
            BuildingLevelData d = LevelData(level);
            if (d == null) return new long[Columns.Length];
            return new long[] { level, BatchLimit(level), d.powerContribution, d.upgradeDurationSeconds };
        }

        private static BuildingLevelData LevelData(int level) =>
            Game.BuildingDb != null ? HeadquartersProgression.ResolveLevelData(Game.BuildingDb.Get("barracks"), level) : null;

        /// <summary>BaseBatchLimit + BatchLimitPerBuildingLevel * level (mirrors TroopService constants).</summary>
        private static long BatchLimit(int level) =>
            TroopService.BaseBatchLimit + (long)TroopService.BatchLimitPerBuildingLevel * System.Math.Max(0, level);
    }

    // ------------------------------------------------------------------ TANK FACTORY

    public sealed class TankFactoryUpgradeStats : IBuildingUpgradeStats
    {
        private static readonly string[] Columns = { "hq.col.level", "bi.stat.trainbatch", "bi.power", "hq.stat.time" };

        public string BuildingId => "tank_factory";
        public string TitleKey => "building.tank_factory";
        public string StatsTitleKey => "bi.stat.training";
        public int MaxLevel => 35;
        public IReadOnlyList<string> TableColumns => Columns;
        public int TableLevels => 35;
        public int DurationColumn => 3;

        public IReadOnlyList<BuildingStatRow> Compare(int level, int nextLevel)
        {
            BuildingLevelData now = LevelData(level), next = LevelData(nextLevel);
            var rows = new List<BuildingStatRow>();
            if (now == null) return rows;
            rows.Add(new BuildingStatRow("bi.stat.trainbatch", BatchLimit(level), nextLevel > level ? (long?)BatchLimit(nextLevel) : null));
            rows.Add(new BuildingStatRow("bi.power", now.powerContribution, next?.powerContribution));
            return rows;
        }

        public long[] TableRow(int level)
        {
            BuildingLevelData d = LevelData(level);
            return d == null ? new long[Columns.Length] : new long[] { level, BatchLimit(level), d.powerContribution, d.upgradeDurationSeconds };
        }

        private static BuildingLevelData LevelData(int level) =>
            Game.BuildingDb != null ? HeadquartersProgression.ResolveLevelData(Game.BuildingDb.Get("tank_factory"), level) : null;

        private static long BatchLimit(int level) =>
            TroopService.BaseBatchLimit + (long)TroopService.BatchLimitPerBuildingLevel * System.Math.Max(0, level);
    }

    // ------------------------------------------------------------------ AIR BASE

    public sealed class AirBaseUpgradeStats : IBuildingUpgradeStats
    {
        private static readonly string[] Columns = { "hq.col.level", "bi.stat.trainbatch", "bi.power", "hq.stat.time" };

        public string BuildingId => "air_base";
        public string TitleKey => "building.air_base";
        public string StatsTitleKey => "bi.stat.training";
        public int MaxLevel => 35;
        public IReadOnlyList<string> TableColumns => Columns;
        public int TableLevels => 35;
        public int DurationColumn => 3;

        public IReadOnlyList<BuildingStatRow> Compare(int level, int nextLevel)
        {
            BuildingLevelData now = LevelData(level), next = LevelData(nextLevel);
            var rows = new List<BuildingStatRow>();
            if (now == null) return rows;
            rows.Add(new BuildingStatRow("bi.stat.trainbatch", BatchLimit(level), nextLevel > level ? (long?)BatchLimit(nextLevel) : null));
            rows.Add(new BuildingStatRow("bi.power", now.powerContribution, next?.powerContribution));
            return rows;
        }

        public long[] TableRow(int level)
        {
            BuildingLevelData d = LevelData(level);
            return d == null ? new long[Columns.Length] : new long[] { level, BatchLimit(level), d.powerContribution, d.upgradeDurationSeconds };
        }

        private static BuildingLevelData LevelData(int level) =>
            Game.BuildingDb != null ? HeadquartersProgression.ResolveLevelData(Game.BuildingDb.Get("air_base"), level) : null;

        private static long BatchLimit(int level) =>
            TroopService.BaseBatchLimit + (long)TroopService.BatchLimitPerBuildingLevel * System.Math.Max(0, level);
    }

    // ------------------------------------------------------------------ RESEARCH LAB

    public sealed class ResearchLabUpgradeStats : IBuildingUpgradeStats
    {
        private static readonly string[] Columns = { "hq.col.level", "bi.power", "hq.stat.time" };

        public string BuildingId => "research_lab";
        public string TitleKey => "building.lab";
        public string StatsTitleKey => "bi.stat.research";
        public int MaxLevel => 35;
        public IReadOnlyList<string> TableColumns => Columns;
        public int TableLevels => 35;
        public int DurationColumn => 2;

        public IReadOnlyList<BuildingStatRow> Compare(int level, int nextLevel)
        {
            BuildingLevelData now = LevelData(level), next = LevelData(nextLevel);
            var rows = new List<BuildingStatRow>();
            if (now == null) return rows;
            rows.Add(new BuildingStatRow("bi.power", now.powerContribution, next?.powerContribution));
            return rows;
        }

        public long[] TableRow(int level)
        {
            BuildingLevelData d = LevelData(level);
            return d == null ? new long[Columns.Length] : new long[] { level, d.powerContribution, d.upgradeDurationSeconds };
        }

        private static BuildingLevelData LevelData(int level) =>
            Game.BuildingDb != null ? HeadquartersProgression.ResolveLevelData(Game.BuildingDb.Get("research_lab"), level) : null;
    }

    // ------------------------------------------------------------------ HOSPITAL

    public sealed class HospitalUpgradeStats : IBuildingUpgradeStats
    {
        private static readonly string[] Columns = { "hq.col.level", "bi.stat.heal_capacity", "bi.power", "hq.stat.time" };

        public string BuildingId => "hospital";
        public string TitleKey => "building.hospital";
        public string StatsTitleKey => "bi.stat.healing";
        public int MaxLevel => 35;
        public IReadOnlyList<string> TableColumns => Columns;
        public int TableLevels => 35;
        public int DurationColumn => 3;

        public IReadOnlyList<BuildingStatRow> Compare(int level, int nextLevel)
        {
            BuildingLevelData now = LevelData(level), next = LevelData(nextLevel);
            var rows = new List<BuildingStatRow>();
            if (now == null) return rows;
            rows.Add(new BuildingStatRow("bi.stat.heal_capacity", HealCapacity(level), nextLevel > level ? (long?)HealCapacity(nextLevel) : null));
            rows.Add(new BuildingStatRow("bi.power", now.powerContribution, next?.powerContribution));
            return rows;
        }

        public long[] TableRow(int level)
        {
            BuildingLevelData d = LevelData(level);
            return d == null ? new long[Columns.Length] : new long[] { level, HealCapacity(level), d.powerContribution, d.upgradeDurationSeconds };
        }

        private static BuildingLevelData LevelData(int level) =>
            Game.BuildingDb != null ? HeadquartersProgression.ResolveLevelData(Game.BuildingDb.Get("hospital"), level) : null;

        /// <summary>HospitalService.BaseCapacity + CapacityPerLevel * level (mirrors HospitalService constants).</summary>
        private static long HealCapacity(int level) =>
            HospitalService.BaseCapacity + (long)HospitalService.CapacityPerLevel * System.Math.Max(0, level);
    }

    // ======================================================================
    // BuildingUpgradeScreenRouter
    // BuildingInfoPanel'in "Yükselt" butonu hangi binayı hangi ekrana göndereceğini bilir.
    // ======================================================================
    public static class BuildingUpgradeScreenRouter
    {
        /// <summary>
        /// Returns the IBuildingUpgradeStats for <paramref name="type"/> if that building has a
        /// premium full-screen page. Returns null for buildings that still use the bottom sheet.
        /// </summary>
        public static IBuildingUpgradeStats StatsFor(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.Headquarters:    return new HeadquartersUpgradeStats();
                case BuildingType.Barracks:        return new BarracksUpgradeStats();
                case BuildingType.TankFactory:     return new TankFactoryUpgradeStats();
                case BuildingType.AirBase:         return new AirBaseUpgradeStats();
                case BuildingType.ResearchLaboratory: return new ResearchLabUpgradeStats();
                case BuildingType.MilitaryHospital:   return new HospitalUpgradeStats();
                default:                           return null;
            }
        }

        public static bool HasPremiumPage(BuildingType type) => StatsFor(type) != null;
    }
}
