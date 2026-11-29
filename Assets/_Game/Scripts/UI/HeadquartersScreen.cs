using System.Collections.Generic;
using Deadzone.Buildings;

namespace Deadzone.UI
{
    /// <summary>
    /// Entry point of the Headquarters upgrade page: the shared BuildingUpgradePanel with the HQ V1 officer table. Other buildings will
    /// open the same panel with their own IBuildingUpgradeStats once their stats are decided.
    /// </summary>
    public static class HeadquartersScreen
    {
        public const string HqId = "headquarters";

        /// <summary>The open HQ page, or null.</summary>
        public static BuildingUpgradePanel Current =>
            BuildingUpgradePanel.Current != null && BuildingUpgradePanel.Current.BuildingId == HqId ? BuildingUpgradePanel.Current : null;

        public static BuildingUpgradePanel Open(BuildingSelectable building = null) => BuildingUpgradePanel.Open(new HeadquartersUpgradeStats(), building);

        public static void Close()
        {
            if (Current != null) BuildingUpgradePanel.CloseCurrent();
        }
    }

    /// <summary>HQ V1 data for the shared panel: officer cap, attack, SP, defense, HQ power and facility cap per level (HeadquartersProgression).</summary>
    public sealed class HeadquartersUpgradeStats : IBuildingUpgradeStats
    {
        private static readonly string[] Columns = { "hq.col.level", "hq.col.cap", "hq.stat.attack", "hq.stat.sp", "hq.stat.defense", "hq.stat.power", "hq.stat.time" };

        public string BuildingId => HeadquartersScreen.HqId;
        public string TitleKey => "hq.title";
        public string StatsTitleKey => "hq.officer";
        public int MaxLevel => HeadquartersProgressionConfig.MaxLevel;
        public IReadOnlyList<string> TableColumns => Columns;
        public int TableLevels => HeadquartersProgressionConfig.MaxLevel;
        public int DurationColumn => 6;

        public IReadOnlyList<BuildingStatRow> Compare(int level, int nextLevel)
        {
            HeadquartersProgressionConfig.Level now = HeadquartersProgression.Row(level);
            HeadquartersProgressionConfig.Level next = nextLevel > level ? HeadquartersProgression.Row(nextLevel) : null;
            var rows = new List<BuildingStatRow>();
            if (now == null) return rows;
            rows.Add(new BuildingStatRow("hq.stat.cap", now.officerLevelCap, next?.officerLevelCap));
            rows.Add(new BuildingStatRow("hq.stat.attack", now.officerAttack, next?.officerAttack));
            rows.Add(new BuildingStatRow("hq.stat.sp", now.officerSp, next?.officerSp));
            rows.Add(new BuildingStatRow("hq.stat.defense", now.officerDefense, next?.officerDefense));
            rows.Add(new BuildingStatRow("hq.stat.power", now.headquartersPower, next?.headquartersPower));
            rows.Add(new BuildingStatRow("hq.stat.facility", now.facilityLevelCap, next?.facilityLevelCap));
            return rows;
        }

        public long[] TableRow(int level)
        {
            HeadquartersProgressionConfig.Level row = HeadquartersProgression.Row(level);
            if (row == null) return new long[Columns.Length];
            return new long[] { row.level, row.officerLevelCap, row.officerAttack, row.officerSp, row.officerDefense, row.headquartersPower, row.durationSeconds };
        }
    }
}
