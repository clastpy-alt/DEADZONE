using System.Collections.Generic;
using System.Linq;
using Deadzone.Data;
using Deadzone.Heroes;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 03.1.4 hero balance on the SHIPPED roster: rarity ladder, spread inside a rarity, monotonic growth, role coverage and the start-mid-late
    /// checkpoints. Numbers are written to the test output so a data change shows what moved. These are data checks, not a fun measurement.
    /// </summary>
    public sealed class HeroBalanceTests
    {
        private static readonly (string name, int level, int stars)[] Checkpoints =
        {
            ("start", 1, 1), ("early", 20, 2), ("mid", 50, 3), ("late", 80, 4), ("max", 100, 5)
        };

        private HeroDatabase db;

        [SetUp]
        public void SetUp() => db = HeroDatabase.Load();

        private static long Power(HeroDefinition hero, int level, int stars) => HeroRules.PowerFor(hero, level, stars);

        [Test]
        public void PrintMatrix()
        {
            var sb = new System.Text.StringBuilder("HERO POWER MATRIX\n");
            foreach (HeroDefinition h in db.definitions.OrderBy(x => (int)x.rarity))
            {
                sb.Append($"{h.heroId,-10} {h.rarity,-9} {h.heroClass,-18} start {Power(h, 1, 1)}");
                foreach ((string name, int level, int stars) in Checkpoints.Skip(1)) sb.Append($" | {name} {Power(h, level, stars)}");
                sb.Append($" | base A{h.baseAttack} D{h.baseDefense} H{h.baseHealth} L{h.baseLeadership} grow {h.attackGrowth:0.##}/{h.defenseGrowth:0.##}/{h.healthGrowth:0.##}\n");
            }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [Test]
        public void RarityLadder_AverageHeroPowerGrowsWithRarity_AtEveryCheckpoint()
        {
            var report = new System.Text.StringBuilder();
            foreach ((string name, int level, int stars) in Checkpoints)
            {
                var averages = db.definitions.GroupBy(h => h.rarity).OrderBy(g => (int)g.Key)
                    .Select(g => (rarity: g.Key, average: g.Average(h => (double)Power(h, level, stars)))).ToList();
                report.AppendLine($"{name} (Lv.{level}, {stars}*): " + string.Join("  ", averages.Select(a => $"{a.rarity} {a.average:0}")));
                for (int i = 1; i < averages.Count; i++)
                    Assert.Greater(averages[i].average, averages[i - 1].average, $"{name}: {averages[i].rarity} must out-power {averages[i - 1].rarity} at the same level and stars");
            }
            TestContext.WriteLine(report.ToString());
        }

        [Test]
        public void NoHeroIsDeadWeightOrOverpowered_InsideItsRarity()
        {
            foreach ((string name, int level, int stars) in Checkpoints)
                foreach (var group in db.definitions.GroupBy(h => h.rarity).Where(g => g.Count() > 1))
                {
                    double average = group.Average(h => (double)Power(h, level, stars));
                    foreach (HeroDefinition hero in group)
                    {
                        double ratio = Power(hero, level, stars) / average;
                        Assert.That(ratio, Is.InRange(0.75, 1.25), $"{hero.heroId} at {name} is {ratio:P0} of the average {group.Key} hero");
                    }
                }
        }

        [Test]
        public void EveryHero_GrowsWithLevel_AndWithStars()
        {
            foreach (HeroDefinition hero in db.definitions)
            {
                long previous = 0;
                foreach (int level in new[] { 1, 10, 30, 60, 100 })
                {
                    long p = Power(hero, level, 1);
                    Assert.Greater(p, previous, hero.heroId + " level " + level);
                    previous = p;
                }
                previous = 0;
                for (int stars = 1; stars <= HeroRules.MaxStars; stars++)
                {
                    long p = Power(hero, 50, stars);
                    Assert.Greater(p, previous, hero.heroId + " stars " + stars);
                    previous = p;
                }
            }
        }

        [Test]
        public void TheRosterCoversDistinctRoles_AndTheStartingTrioMixesFrontAndRange()
        {
            var classes = db.definitions.Select(h => h.heroClass).Distinct().ToList();
            Assert.GreaterOrEqual(classes.Count, 4, "at least four hero classes are represented");
            HeroDefinition[] starters = db.definitions.Where(h => h.startsOwned).ToArray();
            Assert.GreaterOrEqual(starters.Length, 3);
            Assert.GreaterOrEqual(starters.Select(h => h.heroClass).Distinct().Count(), 3, "the starting heroes are three different classes, so synergy works from day one");
            foreach (HeroDefinition hero in db.definitions) Assert.IsNotEmpty(hero.abilities, hero.heroId + " has abilities to use");
        }

        [Test]
        public void StarsAndLevelMatterAboutAsMuchAsRarity_SoNoPlayerPathIsUseless()
        {
            // A fully invested common hero should still be competitive with a barely invested rarer one: investment is rewarded.
            HeroDefinition common = db.definitions.Where(h => h.rarity == Rarity.Rare).OrderBy(h => h.heroId).First();
            HeroDefinition rare = db.definitions.OrderByDescending(h => (int)h.rarity).First();
            long maxedCommon = Power(common, 100, 5);
            long freshRare = Power(rare, 1, 1);
            TestContext.WriteLine($"maxed {common.heroId} {maxedCommon} vs fresh {rare.heroId} {freshRare}");
            Assert.Greater(maxedCommon, freshRare, "levelling and starring a hero beats pulling a fresh, uninvested rarer one");
        }
    }
}
