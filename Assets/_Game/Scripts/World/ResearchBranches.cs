using System;
using System.Collections.Generic;

namespace Deadzone.World
{
    /// <summary>Player-facing research branches (2026-12-01 spec). Every legacy category maps to exactly one branch.</summary>
    public enum ResearchBranch
    {
        Economy = 0,
        Military = 1,
        Construction = 2,
        Defense = 3,
        Seasonal = 4
    }

    public static class ResearchBranches
    {
        public static ResearchBranch BranchOf(ResearchCategory category) => category switch
        {
            ResearchCategory.Economy => ResearchBranch.Economy,
            ResearchCategory.AllianceCompetition => ResearchBranch.Economy,
            ResearchCategory.Seasonal => ResearchBranch.Seasonal,
            ResearchCategory.Foundations => ResearchBranch.Construction,
            ResearchCategory.BiologicalDefense => ResearchBranch.Defense,
            _ => ResearchBranch.Military
        };

        public static string KeyOf(ResearchBranch branch) => "research.branch." + branch.ToString().ToLowerInvariant();

        public static IEnumerable<ResearchBranch> All()
        {
            yield return ResearchBranch.Economy;
            yield return ResearchBranch.Military;
            yield return ResearchBranch.Construction;
            yield return ResearchBranch.Defense;
            yield return ResearchBranch.Seasonal;
        }

        public static IEnumerable<ResearchDefinition> Technologies(ResearchBranch branch)
        {
            foreach (ResearchDefinition d in ResearchCatalog.Definitions)
                if (d.branch == branch) yield return d;
        }
    }

    /// <summary>Technology power: level 1 gives base power, every further level adds 1.5× the previous level's value.</summary>
    public static class ResearchPower
    {
        public const int BasePower = 100;

        /// <summary>Power added by reaching a level (1-based), e.g. 100, 150, 225, 337, 506.</summary>
        public static long PowerForLevel(int level, int basePower = BasePower)
        {
            if (level <= 0) return 0;
            return (long)Math.Floor(basePower * Math.Pow(1.5, level - 1));
        }

        /// <summary>Total power of a technology at the given level (sum of every level's addition).</summary>
        public static long TechnologyPower(int level, int basePower = BasePower)
        {
            long total = 0;
            for (int i = 1; i <= level; i++) total += PowerForLevel(i, basePower);
            return total;
        }
    }

    /// <summary>Seasonal availability window. The first season is data, not code: a later season only replaces the config.</summary>
    public sealed class SeasonalResearchConfig
    {
        public string seasonId = "season_1";
        public long startUtc = 1_765_843_200; // 2026-12-15 00:00 UTC
        public long endUtc = 1_773_619_200;   // 2027-03-15 00:00 UTC
        public string titleKey = "research.season.season_1";
    }

    public static class SeasonalResearch
    {
        /// <summary>Replace when the next season starts (server/live-ops data later).</summary>
        public static SeasonalResearchConfig Current { get; set; } = new SeasonalResearchConfig();

        public static bool IsActive(long nowUtc) => Current != null && nowUtc >= Current.startUtc && nowUtc < Current.endUtc;

        public static bool HasEnded(long nowUtc) => Current == null || nowUtc >= Current.endUtc;

        public static long SecondsLeft(long nowUtc) => Current == null ? 0 : Math.Max(0, Current.endUtc - nowUtc);
    }
}
