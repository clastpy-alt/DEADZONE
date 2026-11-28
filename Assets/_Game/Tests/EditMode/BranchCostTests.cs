using System.Collections.Generic;
using System.Linq;
using Deadzone.Troops;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 04.1.2 cost and training-time comparison by branch at equal tier. Power per resource spent and per training second must stay in one
    /// league across Infantry, Tank, Aircraft and Support fighters; the premium of aircraft and tanks is speed, carry and counters, not a free
    /// lunch. Every resource counts the same here (a flat sum), so this is a sanity bound, not an economy model.
    /// </summary>
    public sealed class BranchCostTests
    {
        // Utility units are bought for scouting, healing, building or hauling; their combat power is not what they cost.
        private static readonly HashSet<string> Utility = new HashSet<string> { "scout_helicopter", "medical_unit", "engineering_unit", "logistics_unit" };

        private static IEnumerable<TroopDefinition> Fighters(int tier) =>
            TroopCatalog.All.Where(d => d.tier == tier && !Utility.Contains(d.unitId));

        private static double PowerPerResource(TroopDefinition d) => d.combatPower / (double)d.cost.Sum(c => c.amount);
        private static double PowerPerSecond(TroopDefinition d) => d.combatPower / (double)d.trainSeconds;

        [Test]
        public void PrintComparison()
        {
            var sb = new System.Text.StringBuilder("BRANCH COST AND TIME (tier 1)\n");
            foreach (TroopDefinition d in TroopCatalog.All.Where(x => x.tier == 1).OrderBy(x => (int)x.branch))
                sb.AppendLine($"{d.unitId,-18} {d.branch,-9} power {d.combatPower,4} cost {d.cost.Sum(c => c.amount),4} time {d.trainSeconds,3}s  power/resource {PowerPerResource(d):0.00}  power/second {PowerPerSecond(d):0.0}  speed {d.moveSpeed:0.0}  carry {d.carryCapacity}");
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(10)]
        public void FightersOfEveryBranch_CostAboutTheSamePerPower(int tier)
        {
            var byBranch = Fighters(tier).GroupBy(d => d.branch).ToDictionary(g => g.Key, g => g.Average(PowerPerResource));
            TestContext.WriteLine($"tier {tier}: " + string.Join("  ", byBranch.Select(kv => $"{kv.Key} {kv.Value:0.00}")));
            double ratio = byBranch.Values.Max() / byBranch.Values.Min();
            Assert.Less(ratio, 2.0, "the best-value branch is under twice as cheap per power as the worst");
        }

        [TestCase(1)]
        [TestCase(5)]
        [TestCase(10)]
        public void FightersOfEveryBranch_TrainAboutAsFastPerPower(int tier)
        {
            var byBranch = Fighters(tier).GroupBy(d => d.branch).ToDictionary(g => g.Key, g => g.Average(PowerPerSecond));
            TestContext.WriteLine($"tier {tier}: " + string.Join("  ", byBranch.Select(kv => $"{kv.Key} {kv.Value:0.0}")));
            double ratio = byBranch.Values.Max() / byBranch.Values.Min();
            Assert.Less(ratio, 2.5, "the quickest branch is under 2.5 times faster to field per power than the slowest");
        }

        [Test]
        public void NoFighterIsATrap_InsideItsBranch()
        {
            foreach (var group in Fighters(1).GroupBy(d => d.branch).Where(g => g.Count() > 1))
            {
                double best = group.Max(PowerPerResource);
                foreach (TroopDefinition d in group)
                    Assert.GreaterOrEqual(PowerPerResource(d) / best, 0.5, $"{d.unitId} costs more than twice the best {group.Key} unit per power");
            }
        }

        [Test]
        public void CostPerPower_StaysTheSameFromTierToTier_SoUpgradingNeverBecomesAnEfficiencyTrap()
        {
            foreach (var unit in TroopCatalog.All.Where(d => !Utility.Contains(d.unitId)).GroupBy(d => d.unitId))
            {
                double first = PowerPerResource(unit.First(d => d.tier == 1));
                foreach (TroopDefinition d in unit)
                    Assert.AreEqual(first, PowerPerResource(d), first * 0.06, $"{d.troopId}: cost per power drifts away from tier 1");
            }
        }

        [Test]
        public void TheFasterBranches_PayForTheirSpeedAndReach()
        {
            // Aircraft are the fast, long-range choice; they should not also be the cheapest way to get raw power.
            double air = Fighters(1).Where(d => d.branch == TroopBranch.Aircraft).Average(PowerPerResource);
            double infantry = Fighters(1).Where(d => d.branch == TroopBranch.Infantry).Average(PowerPerResource);
            Assert.LessOrEqual(air, infantry, "aircraft cost at least as much per power as infantry");
            Assert.Greater(Fighters(1).Where(d => d.branch == TroopBranch.Aircraft).Average(d => d.moveSpeed),
                Fighters(1).Where(d => d.branch == TroopBranch.Infantry).Average(d => d.moveSpeed) * 1.5, "and they are clearly faster on the map");
        }
    }
}
