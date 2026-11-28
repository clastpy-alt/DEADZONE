using System.Collections.Generic;
using System.Linq;
using Deadzone.Combat;
using Deadzone.Troops;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 03.1.4 / 04.2.2 formation presets (Balanced, Assault, Fortress) in the battle simulation: the same army and enemies with each preset's attack and
    /// defense scale, on fixed seeds. A preset that is worse than another in every scenario is a trap, one that is better in every scenario makes the choice meaningless.
    /// </summary>
    public sealed class FormationPresetBalanceTests
    {
        private static readonly int[] Seeds = { 20261129, 7, 91, 1234, 5150 };

        private static List<CombatGroup> Army(FormationPreset preset, int perType)
        {
            SquadService.PresetScales(preset, out double attack, out double defense);
            var groups = new List<CombatGroup>();
            foreach (TroopDefinition d in TroopCatalog.All)
                if (d.active && d.tier == 1 && d.unitId != "scout_helicopter" && d.unitId != "medical_unit" && d.unitId != "engineering_unit" && d.unitId != "logistics_unit")
                    groups.Add(CombatGroup.FromTroop(d, perType, SquadService.DefaultRow(d.branch), attack, defense));
            return groups;
        }

        private static List<CombatGroup> Horde(params (ZombieKind kind, long count)[] mix) =>
            mix.Select(m => CombatGroup.FromZombie(m.kind, m.count, 6, m.kind == ZombieKind.Walker ? CombatRow.Front : CombatRow.Back)).ToList();

        private static readonly (string name, (ZombieKind, long)[] mix)[] Scenarios =
        {
            ("walker swarm", new[] { (ZombieKind.Walker, 2400L) }),
            ("runner rush", new[] { (ZombieKind.Runner, 1800L), (ZombieKind.Walker, 600L) }),
            ("armored push", new[] { (ZombieKind.ArmoredInfected, 900L), (ZombieKind.Walker, 600L) }),
            ("mixed", new[] { (ZombieKind.Walker, 800L), (ZombieKind.Runner, 600L), (ZombieKind.ArmoredInfected, 400L) }),
        };

        /// <summary>Own survivors plus zombies killed, averaged over the seeds: one number for how well the fight went.</summary>
        private static double Score(FormationPreset preset, (ZombieKind, long)[] mix, int perType)
        {
            double total = 0;
            foreach (int seed in Seeds)
            {
                CombatResult r = CombatEngine.Run(Army(preset, perType), Horde(mix.Select(m => (m.Item1, m.Item2)).ToArray()), seed);
                total += r.groups.Where(g => g.side == CombatSide.Player).Sum(g => g.survivors) + r.ZombiesKilled();
            }
            return total / Seeds.Length;
        }

        [Test]
        public void PrintScores()
        {
            var sb = new System.Text.StringBuilder("FORMATION PRESETS (own survivors + zombies killed, 5 seeds)");
            sb.AppendLine();
            foreach (int perType in new[] { 150, 400 })
                foreach (var scenario in Scenarios)
                    sb.AppendLine($"{perType,4}/type  {scenario.name,-13} " + string.Join("  ", System.Enum.GetValues(typeof(FormationPreset)).Cast<FormationPreset>().Select(p => $"{p} {Score(p, scenario.mix, perType),7:0}")));
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        private static List<CombatGroup> ScaledArmy(double attack, double defense, double health, int perType)
        {
            var groups = new List<CombatGroup>();
            foreach (TroopDefinition d in TroopCatalog.All)
                if (d.active && d.tier == 1 && d.unitId != "scout_helicopter" && d.unitId != "medical_unit" && d.unitId != "engineering_unit" && d.unitId != "logistics_unit")
                {
                    CombatGroup g = CombatGroup.FromTroop(d, perType, SquadService.DefaultRow(d.branch), attack, defense);
                    g.hpPerUnit *= health; g.totalHp *= health;
                    groups.Add(g);
                }
            return groups;
        }

        [Test]
        public void PrintCandidates()
        {
            var sets = new (string name, (double a, double d, double h) assault, (double a, double d, double h) fortress)[]
            {
                ("H", (1.10, 0.92, 0.95), (0.95, 1.08, 1.06)),
                ("I", (1.10, 0.90, 0.95), (0.94, 1.10, 1.07)),
                ("J", (1.12, 0.90, 0.95), (0.94, 1.10, 1.05)),
                ("K", (1.10, 0.92, 0.96), (0.95, 1.08, 1.04)),
            };
            var sb = new System.Text.StringBuilder("PRESET CANDIDATES: survivors difference to Balanced (+ better) per cell, 5 seeds");
            sb.AppendLine();
            foreach (var set in sets)
            {
                var assault = new List<double>(); var fortress = new List<double>();
                foreach (int perType in new[] { 100, 150, 250, 400 })
                    foreach (var scenario in Scenarios)
                    {
                        double Survivors((double a, double d, double h) t)
                        {
                            double total = 0;
                            foreach (int seed in Seeds)
                            {
                                CombatResult r = CombatEngine.Run(ScaledArmy(t.a, t.d, t.h, perType), Horde(scenario.mix.Select(m => (m.Item1, m.Item2)).ToArray()), seed);
                                total += r.groups.Where(g => g.side == CombatSide.Player).Sum(g => g.survivors);
                            }
                            return total / Seeds.Length;
                        }
                        double balanced = Survivors((1, 1, 1));
                        assault.Add(Survivors(set.assault) - balanced);
                        fortress.Add(Survivors(set.fortress) - balanced);
                    }
                sb.AppendLine($"{set.name}: Assault  " + string.Join(" ", assault.Select(v => $"{v,5:0}")));
                sb.AppendLine($"{set.name}: Fortress " + string.Join(" ", fortress.Select(v => $"{v,5:0}")));
            }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }
    }
}
