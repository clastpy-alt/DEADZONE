using System;

namespace Deadzone.Shop
{
    /// <summary>
    /// VIP 1–18 design table (2026-12-01 spec). Level 10 costs 250.000 VIP points in total; the levels
    /// before and after follow a smooth curve. Bonuses are cumulative and reach these totals at VIP 18:
    /// officer SP +12%, officer attack +12.5%, officer defence +12.5%, wood production +25%,
    /// research speed +30%, recruitment speed +15%.
    /// </summary>
    public static class VipPlan
    {
        public const int MaxLevel = 18;
        public const long Level10Cost = 250_000;

        /// <summary>Cumulative VIP points needed for each level (index 0 = VIP 0).</summary>
        private static readonly long[] CostByLevel =
        {
            0,
            100, 500, 1_500, 4_000, 9_000, 20_000, 45_000, 90_000, 160_000, 250_000,
            380_000, 550_000, 760_000, 1_020_000, 1_330_000, 1_700_000, 2_140_000, 2_650_000
        };

        public static long CostFor(int level)
        {
            if (level <= 0) return 0;
            return level >= MaxLevel ? CostByLevel[MaxLevel] : CostByLevel[level];
        }

        public static int LevelFor(long points)
        {
            int level = 0;
            while (level < MaxLevel && points >= CostByLevel[level + 1]) level++;
            return level;
        }

        // ------------------------------------------------------------------ per-level bonuses (cumulative totals below)

        private sealed class Row
        {
            public double wood, energy, officerSp, officerAttack, officerDefence, research, recruit;
        }

        private static readonly Row[] Rows = BuildRows();

        private static Row[] BuildRows()
        {
            var rows = new Row[MaxLevel + 1];
            for (int i = 0; i <= MaxLevel; i++) rows[i] = new Row();
            void Add(int level, double wood = 0, double energy = 0, double sp = 0, double attack = 0, double defence = 0, double research = 0, double recruit = 0)
            {
                rows[level].wood += wood; rows[level].energy += energy; rows[level].officerSp += sp;
                rows[level].officerAttack += attack; rows[level].officerDefence += defence;
                rows[level].research += research; rows[level].recruit += recruit;
            }

            // Wood: the spec starts with +5% at VIP 1 and +5% at VIP 2, then +1% per level up to VIP 17 (25% total).
            Add(1, wood: 5);
            Add(2, wood: 5, energy: 5);
            for (int level = 3; level <= 17; level++) Add(level, wood: 1);

            Add(3, research: 5);
            Add(4, sp: 2, recruit: 3);
            Add(5, attack: 3);
            Add(6, energy: 3, defence: 3);
            Add(7, research: 5);
            Add(8, sp: 2, recruit: 3);
            Add(9, attack: 3);
            Add(10, defence: 3);
            Add(11, research: 5);
            Add(12, energy: 3, sp: 3, recruit: 3);
            Add(13, attack: 3);
            Add(14, research: 5, defence: 3);
            Add(15, sp: 2, recruit: 3);
            Add(16, energy: 2, research: 5);
            Add(18, energy: 2, sp: 3, attack: 3.5, defence: 3.5, research: 5, recruit: 3);
            return rows;
        }

        /// <summary>Bonus gained by reaching this level (difference to the previous level).</summary>
        public static double BonusDelta(int level, VipBonus kind)
            => Math.Max(0, BonusFor(level, kind) - BonusFor(level - 1, kind));

        /// <summary>Cumulative bonus in percent at the given level (server of truth for every VIP effect).</summary>
        public static double BonusFor(int level, VipBonus kind)
        {
            level = Math.Clamp(level, 0, MaxLevel);
            double total = 0;
            for (int i = 1; i <= level; i++)
            {
                Row row = Rows[i];
                total += kind switch
                {
                    VipBonus.WoodProduction => row.wood,
                    VipBonus.EnergyProduction => row.energy,
                    VipBonus.OfficerSp => row.officerSp,
                    VipBonus.OfficerAttack => row.officerAttack,
                    VipBonus.OfficerDefence => row.officerDefence,
                    VipBonus.ResearchSpeed => row.research,
                    VipBonus.RecruitSpeed => row.recruit,
                    _ => 0
                };
            }
            return total;
        }
    }

    public enum VipBonus
    {
        WoodProduction,
        EnergyProduction,
        OfficerSp,
        OfficerAttack,
        OfficerDefence,
        ResearchSpeed,
        RecruitSpeed
    }
}
