using System;
using System.Collections.Generic;

namespace Deadzone.Combat
{
    public enum BattleAdviceKind { None = 0, FrontCollapse = 1, Outnumbered = 2, CloseDefeat = 3, NoTroops = 4, HeavyLosses = 5 }

    public struct BattleAdvice
    {
        public BattleAdviceKind kind;
        /// <summary>FrontCollapse: the round the front line fell (replay jumps there).</summary>
        public int round;
        /// <summary>Outnumbered/CloseDefeat: percent of the enemy still standing. HeavyLosses: percent of troops lost.</summary>
        public int percent;
    }

    /// <summary>
    /// 04.4.6: turns the facts of a battle report into one plain-language reason. Only verifiable data is used: group rows and the round-by-round alive counts
    /// (while the fight is fresh), the enemy that was left standing and the troop losses. Nothing is guessed.
    /// </summary>
    public static class BattleAdvisor
    {
        public const int HeavyLossPercent = 40;
        public const int CloseDefeatPercent = 25;

        /// <summary>First round (index into the timeline) in which every player troop group of the front row is gone while a player group is still alive. -1 when it never happened.</summary>
        public static int FrontFellRound(IList<CombatGroupReport> groups, IList<long[]> timeline)
        {
            if (groups == null || timeline == null) return -1;
            var front = new List<int>();
            for (int i = 0; i < groups.Count; i++)
            {
                CombatGroupReport g = groups[i];
                if (g.side == CombatSide.Player && !g.isHero && !g.isStructure && g.row == CombatRow.Front) front.Add(i);
            }
            if (front.Count == 0) return -1;
            for (int round = 0; round < timeline.Count; round++)
            {
                long[] alive = timeline[round];
                bool frontAlive = false;
                foreach (int i in front) if (i < alive.Length && alive[i] > 0) frontAlive = true;
                if (frontAlive) continue;
                for (int i = 0; i < groups.Count && i < alive.Length; i++)
                    if (groups[i].side == CombatSide.Player && !front.Contains(i) && alive[i] > 0) return round;
                return -1; // everything fell together: no "unprotected back line"
            }
            return -1;
        }

        public static BattleAdvice Analyze(BattleReportData report)
        {
            var none = new BattleAdvice { kind = BattleAdviceKind.None };
            if (report == null || report.lines == null || report.lines.Count == 0) return none;

            long troopsInitial = 0, troopsLost = 0, enemyInitial = 0, enemyRemaining = 0;
            int troopGroups = 0;
            foreach (BattleReportLine line in report.lines)
            {
                if (line.side == CombatSide.Zombie) { enemyInitial += line.initial; enemyRemaining += Math.Max(0, line.initial - line.lost); }
                else if (!line.isHero && !line.isStructure) { troopsInitial += line.initial; troopsLost += line.lost; troopGroups++; }
            }

            if (report.victory)
            {
                int lostPercent = troopsInitial <= 0 ? 0 : (int)(100 * troopsLost / troopsInitial);
                return lostPercent >= HeavyLossPercent ? new BattleAdvice { kind = BattleAdviceKind.HeavyLosses, percent = lostPercent } : none;
            }

            if (troopGroups == 0) return new BattleAdvice { kind = BattleAdviceKind.NoTroops };
            if (report.frontFellRound >= 0) return new BattleAdvice { kind = BattleAdviceKind.FrontCollapse, round = report.frontFellRound };
            int enemyPercent = enemyInitial <= 0 ? 0 : (int)(100 * enemyRemaining / enemyInitial);
            return new BattleAdvice { kind = enemyPercent <= CloseDefeatPercent ? BattleAdviceKind.CloseDefeat : BattleAdviceKind.Outnumbered, percent = enemyPercent };
        }
    }
}
