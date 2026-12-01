using System.Collections.Generic;
using System.Linq;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Troops;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 03.1.4 hero balance in the battle simulation: the same fixed army and horde with each shipped hero added, at equal level and stars,
    /// on a fixed seed. Shows which heroes carry a fight and which are dead weight. Data check on the simulation, not a fun measurement.
    /// </summary>
    public sealed class HeroCombatBalanceTests
    {
        /// <summary>"cap" = HeroRules.MaxLevel (officer cap at HQ 30), DZ-022: rarity order must also hold after the 150-level extension.</summary>
        private static readonly (string name, int level, int stars)[] Checkpoints = { ("start", 1, 1), ("mid", 50, 3), ("max", 100, 5), ("cap", HeroRules.MaxLevel, 5) };
        private static readonly int[] InvestedCheckpoints = { 1, 2, 3 };
        private static readonly int[] Seeds = { 20261129, 7, 91, 1234, 5150 };

        private HeroDatabase db;

        [SetUp]
        public void SetUp() => db = HeroDatabase.Load();

        private static List<CombatGroup> Army()
        {
            var groups = new List<CombatGroup>();
            foreach (TroopDefinition d in TroopCatalog.All)
                if (d.active && d.tier == 1) groups.Add(CombatGroup.FromTroop(d, 400, SquadService.DefaultRow(d.branch)));
            return groups;
        }

        private const int HordeSize = 500;

        private static List<CombatGroup> Horde()
        {
            var groups = new List<CombatGroup>();
            foreach (ZombieKind kind in System.Enum.GetValues(typeof(ZombieKind)))
                groups.Add(CombatGroup.FromZombie(kind, HordeSize, 3, kind == ZombieKind.Walker ? CombatRow.Front : CombatRow.Back));
            return groups;
        }

        private static CombatResult Fight(HeroDefinition hero, int level, int stars, int seed)
        {
            List<CombatGroup> player = Army();
            if (hero != null)
            {
                var instance = new HeroInstanceData { heroId = hero.heroId, level = level, stars = stars };
                player.Insert(0, SquadService.HeroGroup(hero, instance, HeroRules.StatsFor(hero, level, stars), 1, 1));
            }
            return CombatEngine.Run(player, Horde(), seed);
        }

        private static long TroopsSaved(CombatResult r) => r.groups.Where(g => g.side == CombatSide.Player && !g.isHero).Sum(g => g.survivors);

        /// <summary>
        /// How much the hero changes the outcome: zombies killed plus own troops kept, against the same fight without the hero, averaged over
        /// several seeds so one lucky critical hit does not decide.
        /// </summary>
        private static double Contribution(HeroDefinition hero, int level, int stars)
        {
            double total = 0;
            foreach (int seed in Seeds)
            {
                CombatResult without = Fight(null, level, stars, seed), with = Fight(hero, level, stars, seed);
                total += (with.ZombiesKilled() - without.ZombiesKilled()) + (TroopsSaved(with) - TroopsSaved(without));
            }
            return total / Seeds.Length;
        }

        [Test]
        public void PrintContributions()
        {
            var sb = new System.Text.StringBuilder("HERO COMBAT CONTRIBUTION (average of " + Seeds.Length + " seeds)");
            sb.AppendLine();
            CombatResult baseline = Fight(null, 1, 1, Seeds[0]);
            sb.AppendLine($"no hero: rounds {baseline.rounds}, zombies killed {baseline.ZombiesKilled()}, troops kept {TroopsSaved(baseline)}");
            foreach (HeroDefinition h in db.definitions.OrderBy(x => (int)x.rarity))
            {
                sb.Append($"{h.heroId,-10} {h.rarity,-9} {h.heroClass,-18}");
                foreach ((string name, int level, int stars) in Checkpoints) sb.Append($" | {name} {Contribution(h, level, stars),7:0}");
                sb.AppendLine();
            }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        /// <summary>DZ-022 tuning aid: contribution at the level cap for each late-growth share (0..1). Writes Logs/hero_late_growth_sweep.txt.</summary>
        [Test, Explicit("DZ-022 design sweep: run on demand")]
        public void SweepLateGrowthFactor()
        {
            var sb = new System.Text.StringBuilder("DZ-022 late growth sweep: contribution at level " + HeroRules.MaxLevel + ", 5 stars\nshare ");
            List<HeroDefinition> heroes = db.definitions.OrderBy(x => (int)x.rarity).ToList();
            foreach (HeroDefinition h in heroes) sb.Append($"| {h.heroId} {h.rarity} ");
            sb.AppendLine();
            for (int step = 0; step <= 10; step++)
            {
                double share = step / 10.0;
                sb.Append($"{share,5:0.0} ");
                foreach (HeroDefinition h in heroes)
                {
                    double total = 0;
                    HeroStats stats = HeroRules.StatsFor(h, HeroRules.MaxLevel, 5, h.starBonus, share);
                    foreach (int seed in Seeds)
                    {
                        CombatResult without = Fight(null, 1, 1, seed), with = FightWith(h, HeroRules.MaxLevel, 5, stats, seed);
                        total += (with.ZombiesKilled() - without.ZombiesKilled()) + (TroopsSaved(with) - TroopsSaved(without));
                    }
                    sb.Append($"| {total / Seeds.Length,7:0} ");
                }
                sb.AppendLine();
            }
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllText("Logs/hero_late_growth_sweep.txt", sb.ToString());
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        private static CombatResult FightWith(HeroDefinition hero, int level, int stars, HeroStats stats, int seed)
        {
            List<CombatGroup> player = Army();
            var instance = new HeroInstanceData { heroId = hero.heroId, level = level, stars = stars };
            player.Insert(0, SquadService.HeroGroup(hero, instance, stats, 1, 1));
            return CombatEngine.Run(player, Horde(), seed);
        }

        private double[] Row(HeroDefinition hero) => Checkpoints.Select(c => Contribution(hero, c.level, c.stars)).ToArray();

        [Test]
        public void TheStartingHeroes_HelpFromTheFirstFight()
        {
            foreach (HeroDefinition hero in db.definitions.Where(h => h.startsOwned))
                Assert.GreaterOrEqual(Contribution(hero, 1, 1), 30, hero.heroId + " is worth almost nothing at level 1: a new player would feel no hero");
        }

        [Test]
        public void EveryHero_HelpsTheFight_AtMidAndMaxInvestment()
        {
            foreach (HeroDefinition hero in db.definitions)
            {
                double[] row = Row(hero);
                Assert.GreaterOrEqual(row[1], 100, hero.heroId + " at mid investment");
                Assert.GreaterOrEqual(row[2], 150, hero.heroId + " at max investment");
                Assert.GreaterOrEqual(row[3], row[2], hero.heroId + " must not get worse from level 100 to the level cap");
            }
        }

        [Test]
        public void CombatContribution_FollowsRarity_AtMidAndMaxInvestment()
        {
            var rows = db.definitions.Select(h => (hero: h, values: Row(h))).ToList();
            foreach (int checkpoint in InvestedCheckpoints)
            {
                var averages = rows.GroupBy(r => r.hero.rarity).OrderBy(g => (int)g.Key).Select(g => (rarity: g.Key, average: g.Average(r => r.values[checkpoint]))).ToList();
                TestContext.WriteLine(Checkpoints[checkpoint].name + ": " + string.Join("  ", averages.Select(a => $"{a.rarity} {a.average:0}")));
                for (int i = 1; i < averages.Count; i++)
                    Assert.Greater(averages[i].average, averages[i - 1].average, $"{Checkpoints[checkpoint].name}: {averages[i].rarity} heroes must change a fight more than {averages[i - 1].rarity} ones");
            }
        }

        [Test]
        public void NoHeroCarriesOrTrailsItsRarityByMoreThanAThird_InCombat()
        {
            var rows = db.definitions.Select(h => (hero: h, values: Row(h))).ToList();
            foreach (int checkpoint in InvestedCheckpoints)
                foreach (var group in rows.GroupBy(r => r.hero.rarity).Where(g => g.Count() > 1))
                {
                    double average = group.Average(r => r.values[checkpoint]);
                    foreach (var row in group)
                        Assert.That(row.values[checkpoint] / average, Is.InRange(0.7, 1.3), $"{row.hero.heroId} at {Checkpoints[checkpoint].name} against the average {group.Key} hero");
                }
        }
    }
}
