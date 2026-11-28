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
        private static readonly (string name, int level, int stars)[] Checkpoints = { ("start", 1, 1), ("mid", 50, 3), ("max", 100, 5) };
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
    }
}
