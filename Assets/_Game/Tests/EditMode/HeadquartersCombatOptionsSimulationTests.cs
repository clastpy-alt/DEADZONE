using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Heroes;
using Deadzone.Troops;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// DZ-012 design simulation (NOT a rule, nothing in the game changes): how the HQ V1 officer stats could enter combat.
    ///   A = HQ only sets the officer level cap (current game).
    ///   B = a fixed share of the officer attack/defense is added to the hero's own combat stats (k = 2 % and 5 %).
    ///   C = a separate army command bonus: troops get up to +10 % attack and +10 % defense at HQ 30 (scaled by the officer table).
    /// SP is not used in any option (its meaning is undefined). Same fixed army, horde and seeds as HeroCombatBalanceTests.
    /// Writes Logs/hq_combat_sim.txt; run explicitly.
    /// </summary>
    public sealed class HeadquartersCombatOptionsSimulationTests
    {
        private static readonly int[] Checkpoints = { 1, 5, 10, 15, 20, 25, 30 };
        private static readonly int[] Seeds = { 20261129, 7, 91, 1234, 5150 };
        private const double CommandBonusAtMax = 0.10;

        private enum Option { A, B2, B5, C }

        private static int StarsAt(int hq) => Mathf.Clamp(1 + (hq - 1) / 7, 1, 5);

        private static List<CombatGroup> Army(Option option, HeadquartersProgressionConfig.Level row)
        {
            double atk = 1, def = 1;
            if (option == Option.C)
            {
                HeadquartersProgressionConfig.Level max = HeadquartersProgression.Row(30);
                atk = 1 + CommandBonusAtMax * row.officerAttack / max.officerAttack;
                def = 1 + CommandBonusAtMax * row.officerDefense / max.officerDefense;
            }
            var groups = new List<CombatGroup>();
            foreach (TroopDefinition d in TroopCatalog.All)
                if (d.active && d.tier == 1) groups.Add(CombatGroup.FromTroop(d, 400, SquadService.DefaultRow(d.branch), atk, def));
            return groups;
        }

        private static List<CombatGroup> Horde()
        {
            var groups = new List<CombatGroup>();
            foreach (ZombieKind kind in Enum.GetValues(typeof(ZombieKind)))
                groups.Add(CombatGroup.FromZombie(kind, 500, 3, kind == ZombieKind.Walker ? CombatRow.Front : CombatRow.Back));
            return groups;
        }

        private static HeroStats HeroStatsFor(HeroDefinition hero, int level, int stars, Option option, HeadquartersProgressionConfig.Level row)
        {
            HeroStats stats = HeroRules.StatsFor(hero, level, stars);
            double k = option == Option.B2 ? 0.02 : option == Option.B5 ? 0.05 : 0;
            stats.attack += (int)Math.Round(k * row.officerAttack);
            stats.defense += (int)Math.Round(k * row.officerDefense);
            return stats;
        }

        private static CombatResult Fight(HeroDefinition hero, int hq, Option option, int seed)
        {
            HeadquartersProgressionConfig.Level row = HeadquartersProgression.Row(hq);
            List<CombatGroup> player = Army(option, row);
            if (hero != null)
            {
                int level = Math.Min(HeroRules.MaxLevel, row.officerLevelCap), stars = StarsAt(hq);
                var instance = new HeroInstanceData { heroId = hero.heroId, level = level, stars = stars };
                player.Insert(0, SquadService.HeroGroup(hero, instance, HeroStatsFor(hero, level, stars, option, row), 1, 1));
            }
            return CombatEngine.Run(player, Horde(), seed);
        }

        private static long Kept(CombatResult r) => r.groups.Where(g => g.side == CombatSide.Player && !g.isHero).Sum(g => g.survivors);
        private static double Score(CombatResult r) => r.ZombiesKilled() + Kept(r);

        /// <summary>Average (killed + troops kept) with the hero minus without, under the same option.</summary>
        private static double Contribution(HeroDefinition hero, int hq, Option option) =>
            Seeds.Average(seed => Score(Fight(hero, hq, option, seed)) - Score(Fight(null, hq, option, seed)));

        /// <summary>The whole army without a hero under the option, compared to option A (what the option adds outside the hero).</summary>
        private static double ArmyGain(int hq, Option option) =>
            Seeds.Average(seed => Score(Fight(null, hq, option, seed)) - Score(Fight(null, hq, Option.A, seed)));

        [Test, Explicit("DZ-012 design simulation: run on demand, results go to ECONOMY_BALANCE.md")]
        public void CompareOfficerStatOptions()
        {
            HeroDatabase db = HeroDatabase.Load();
            List<HeroDefinition> heroes = db.definitions.Where(h => h != null).OrderBy(h => (int)h.rarity).ToList();
            var sb = new StringBuilder();
            sb.AppendLine("DZ-012 officer stat options. Contribution = (zombies killed + troops kept) with hero - without, mean of 5 seeds.");
            sb.AppendLine("Hero level = officer cap of the HQ level, stars = 1 + (HQ-1)/7. Army 4 x 400 tier-1, horde 9 x 500 level-3 zombies.");
            foreach (Option option in Enum.GetValues(typeof(Option)))
            {
                sb.AppendLine();
                sb.AppendLine("== Option " + option);
                sb.Append("HQ  | ");
                foreach (HeroDefinition h in heroes) sb.Append($"{h.heroId}({RarityStyle.HeroCode(h.rarity)})".PadRight(15));
                sb.AppendLine("| R / SR / SSR / UR averages            | rarity order | army gain vs A");
                foreach (int hq in Checkpoints)
                {
                    var values = heroes.Select(h => (h, v: Contribution(h, hq, option))).ToList();
                    sb.Append(hq.ToString().PadRight(4)).Append("| ");
                    foreach (var x in values) sb.Append(x.v.ToString("0").PadRight(15));
                    var averages = values.GroupBy(x => x.h.rarity).OrderBy(g => (int)g.Key).Select(g => g.Average(x => x.v)).ToList();
                    bool ordered = true;
                    for (int i = 1; i < averages.Count; i++) ordered &= averages[i] > averages[i - 1];
                    sb.Append("| ").Append(string.Join(" / ", averages.Select(a => a.ToString("0"))).PadRight(38));
                    sb.Append("| ").Append(ordered ? "OK          " : "BROKEN      ");
                    sb.Append("| ").Append(option == Option.A ? "-" : ArmyGain(hq, option).ToString("+0;-0;0"));
                    sb.AppendLine();
                }
            }
            string text = sb.ToString();
            string folder = Path.Combine(Application.dataPath, "..", "Logs");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "hq_combat_sim.txt"), text);
            TestContext.WriteLine(text);
            Assert.Pass();
        }
    }
}
