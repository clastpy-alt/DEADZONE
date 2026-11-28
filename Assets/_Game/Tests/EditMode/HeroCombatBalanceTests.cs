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

        private static readonly string[] Candidates =
        {
            "none",
            "raven.eagle_eye=15@1;raven.headshot=600;nyx.nyx_triage=12;viktor.barrage=400;viktor.armor_plating=16;engineer.engineer_reinforce=30;engineer.engineer_support=20;mira.mira_scan=35;mira.mira_watch=15",
            "raven.eagle_eye=15@1;raven.headshot=600;nyx.nyx_triage=10;nyx.nyx_resolve=6;viktor.barrage=300;viktor.armor_plating=14;engineer.engineer_reinforce=30;engineer.engineer_support=18;mira.mira_scan=40;mira.mira_watch=20"
        };

        [Test]
        public void SweepAbilityValues()
        {
            var sb = new System.Text.StringBuilder("SWEEP");
            sb.AppendLine();
            foreach (string candidate in Candidates)
            {
                sb.AppendLine("== " + candidate);
                var clones = new List<HeroDefinition>();
                foreach (HeroDefinition source in db.definitions)
                {
                    HeroDefinition clone = UnityEngine.Object.Instantiate(source);
                    clones.Add(clone);
                }
                foreach (string change in candidate.Split(';'))
                {
                    if (change == "none") continue;
                    string[] lhs = change.Split('=')[0].Split('.');
                    string[] rhs = change.Split('=')[1].Split('@');
                    HeroAbility ability = clones.First(c => c.heroId == lhs[0]).abilities.First(x => x.abilityId == lhs[1]);
                    ability.value = float.Parse(rhs[0], System.Globalization.CultureInfo.InvariantCulture);
                    if (rhs.Length > 1) ability.requiredStars = int.Parse(rhs[1]);
                }
                var rows = new List<(HeroDefinition hero, double[] values)>();
                foreach (HeroDefinition clone in clones.OrderBy(x => (int)x.rarity))
                {
                    double[] values = Checkpoints.Select(c => Contribution(clone, c.level, c.stars)).ToArray();
                    rows.Add((clone, values));
                    sb.AppendLine($"{clone.heroId,-9} {clone.rarity,-9} | start {values[0],6:0} | mid {values[1],6:0} | max {values[2],6:0}");
                }
                foreach (var group in rows.GroupBy(r => r.hero.rarity))
                    sb.AppendLine($"  avg {group.Key,-9} | start {group.Average(r => r.values[0]),6:0} | mid {group.Average(r => r.values[1]),6:0} | max {group.Average(r => r.values[2]),6:0}");
                foreach (HeroDefinition clone in clones) UnityEngine.Object.DestroyImmediate(clone);
            }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }
    }
}
