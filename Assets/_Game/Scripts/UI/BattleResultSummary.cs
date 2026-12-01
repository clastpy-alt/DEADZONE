using System.Collections.Generic;
using Deadzone.Combat;
using Deadzone.SaveSystem;
using Deadzone.Troops;

namespace Deadzone.UI
{
    /// <summary>What the battle result screen shows, read from a <see cref="BattleReportData"/> (no Unity state, testable).</summary>
    public sealed class BattleResultSummary
    {
        /// <summary>One own group in the loss list: a hero (lost 0 = standing, 1 = fallen) or a troop type with its casualties.</summary>
        public sealed class Loss
        {
            public string nameKey;
            public bool isHero;
            public long initial;
            public long lost;
        }

        /// <summary>Largest number of loss rows the screen draws; the rest is reported as "+N more".</summary>
        public const int MaxLossRows = 8;

        public bool victory;
        public string title;
        public int rounds;
        public long heroExperience;
        public long troopsLost;
        public long troopsInjured;
        public readonly List<Loss> heroes = new List<Loss>();
        public readonly List<Loss> troopLosses = new List<Loss>();
        public readonly List<ResourceAmount> rewards = new List<ResourceAmount>();

        /// <summary>Troop rows beyond <see cref="MaxLossRows"/> minus the hero rows.</summary>
        public int HiddenTroopRows => System.Math.Max(0, troopLosses.Count - (MaxLossRows - heroes.Count));

        public static BattleResultSummary From(BattleReportData report)
        {
            var summary = new BattleResultSummary();
            if (report == null) return summary;

            summary.victory = report.victory;
            summary.title = report.title;
            summary.rounds = report.rounds;
            summary.heroExperience = report.heroExperience;

            foreach (BattleReportLine line in report.lines)
            {
                if (line.side != CombatSide.Player || line.isStructure) continue;
                var loss = new Loss { nameKey = line.nameKey, isHero = line.isHero, initial = line.initial, lost = line.lost };
                if (line.isHero) summary.heroes.Add(loss);
                else if (line.lost > 0) summary.troopLosses.Add(loss);
            }

            foreach (TroopStackData stack in report.casualties) summary.troopsLost += stack.count;
            foreach (TroopStackData stack in report.injured) summary.troopsInjured += stack.count;

            foreach (ResourceAmount reward in report.rewards)
                if (reward != null && reward.amount > 0) summary.rewards.Add(reward);
            return summary;
        }
    }
}
