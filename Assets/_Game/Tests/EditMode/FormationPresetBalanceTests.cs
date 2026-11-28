using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// 03.1.4 / 04.2.2 formation presets (Balanced, Assault, Fortress) in the battle simulation: the same army and enemies with each preset's attack, defense and health
    /// scale, on fixed seeds, over several army sizes and enemy mixes. Each non-balanced preset must be a real trade: better than Balanced in some fights and worse in
    /// others, never better everywhere (Balanced would be a trap) and never worse everywhere (the preset would be a trap). Data check on the simulation, not a fun measurement.
    /// </summary>
    public sealed class FormationPresetBalanceTests
    {
        private static readonly int[] Seeds = { 20261129, 7, 91, 1234, 5150 };
        private static readonly int[] Sizes = { 100, 150, 250, 400 };
        /// <summary>Survivors can differ by a few units from rounding and crits; smaller differences do not count as better or worse.</summary>
        private const double Noise = 3;

        private static readonly (string name, (ZombieKind, long)[] mix)[] Scenarios =
        {
            ("walker swarm", new[] { (ZombieKind.Walker, 2400L) }),
            ("runner rush", new[] { (ZombieKind.Runner, 1800L), (ZombieKind.Walker, 600L) }),
            ("armored push", new[] { (ZombieKind.ArmoredInfected, 900L), (ZombieKind.Walker, 600L) }),
            ("mixed", new[] { (ZombieKind.Walker, 800L), (ZombieKind.Runner, 600L), (ZombieKind.ArmoredInfected, 400L) }),
        };

        private static List<CombatGroup> Army(FormationPreset preset, int perType)
        {
            SquadService.PresetScales(preset, out double attack, out double defense);
            double health = SquadService.PresetHealthScale(preset);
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

        private static List<CombatGroup> Horde((ZombieKind kind, long count)[] mix) =>
            mix.Select(m => CombatGroup.FromZombie(m.kind, m.count, 6, m.kind == ZombieKind.Walker ? CombatRow.Front : CombatRow.Back)).ToList();

        /// <summary>Own troops still standing after the fight, averaged over the seeds.</summary>
        private static double Survivors(FormationPreset preset, (ZombieKind, long)[] mix, int perType)
        {
            double total = 0;
            foreach (int seed in Seeds)
            {
                CombatResult r = CombatEngine.Run(Army(preset, perType), Horde(mix.Select(m => (m.Item1, m.Item2)).ToArray()), seed);
                total += r.groups.Where(g => g.side == CombatSide.Player).Sum(g => g.survivors);
            }
            return total / Seeds.Length;
        }

        private static List<double> DeltasToBalanced(FormationPreset preset)
        {
            var deltas = new List<double>();
            foreach (int size in Sizes)
                foreach (var scenario in Scenarios)
                    deltas.Add(Survivors(preset, scenario.mix, size) - Survivors(FormationPreset.Balanced, scenario.mix, size));
            return deltas;
        }

        [Test]
        public void PrintDeltas()
        {
            var sb = new System.Text.StringBuilder("FORMATION PRESETS: own survivors minus Balanced's (+ better), 4 sizes x 4 enemy mixes, 5 seeds");
            sb.AppendLine();
            foreach (FormationPreset preset in new[] { FormationPreset.Assault, FormationPreset.Fortress })
            {
                SquadService.PresetScales(preset, out double a, out double d);
                sb.AppendLine($"{preset} (attack x{a:0.00}, defense x{d:0.00}, health x{SquadService.PresetHealthScale(preset):0.00}): " + string.Join(" ", DeltasToBalanced(preset).Select(v => $"{v,4:0}")));
            }
            TestContext.WriteLine(sb.ToString());
            Assert.Pass();
        }

        [TestCase(FormationPreset.Assault)]
        [TestCase(FormationPreset.Fortress)]
        public void EachPreset_IsATrade_BetterInSomeFightsAndWorseInOthers(FormationPreset preset)
        {
            List<double> deltas = DeltasToBalanced(preset);
            int better = deltas.Count(v => v > Noise), worse = deltas.Count(v => v < -Noise);
            TestContext.WriteLine($"{preset}: better in {better}, worse in {worse}, level in {deltas.Count - better - worse} of {deltas.Count} fights");
            Assert.GreaterOrEqual(better, 3, $"{preset} is almost never better than Balanced: a trap");
            Assert.GreaterOrEqual(worse, 3, $"{preset} is almost never worse than Balanced: Balanced would be a trap");
        }

        [Test]
        public void NoPreset_IsJustABiggerStatBag()
        {
            // Attack and health multiply into how much a squad can do; a preset must not raise that product above or sink it below Balanced's by much.
            foreach (FormationPreset preset in System.Enum.GetValues(typeof(FormationPreset)))
            {
                SquadService.PresetScales(preset, out double attack, out _);
                double strength = attack * SquadService.PresetHealthScale(preset);
                Assert.That(strength, Is.InRange(0.93, 1.07), $"{preset}: attack x health = {strength:0.000}");
            }
            SquadService.PresetScales(FormationPreset.Balanced, out double ba, out double bd);
            Assert.AreEqual(1.0, ba); Assert.AreEqual(1.0, bd); Assert.AreEqual(1.0, SquadService.PresetHealthScale(FormationPreset.Balanced));
        }

        // ---------------------------------------------------------------- the preset reaches the real battle groups

        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private TroopService troops;
        private SquadService squad;
        private readonly List<Object> created = new List<Object>();

        private static System.Func<BuildingType, int> LevelOf(TestWorld w) => type =>
        {
            int best = 0;
            foreach (BuildingInstanceData instance in w.Buildings.Instances)
            {
                BuildingDefinition d = w.Buildings.GetDefinition(instance.buildingId);
                if (d != null && d.type == type) best = Mathf.Max(best, instance.level);
            }
            return best;
        };

        private void Wire()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = "marcus"; hero.nameKey = "hero.marcus"; hero.heroClass = HeroClass.InfantryCommander;
            hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40; hero.startsOwned = true;
            created.Add(hero);
            heroDb.definitions.Add(hero);
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            if (world == null) return;
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
            world = null;
        }

        [Test]
        public void ThePresetScales_ReachTheBattleGroups_ForHeroesAndTroops()
        {
            Wire();
            squad.AddHero("marcus");
            troops.AddTroops("recruit_t1", 50);
            squad.SetTroops("recruit_t1", 50, CombatRow.Front);

            CombatGroup Group(bool hero) => squad.BuildCombatGroups().First(g => g.isHero == hero);
            double troopHp = Group(false).totalHp, heroHp = Group(true).totalHp, troopAttack = Group(false).attack;

            squad.SetPreset(FormationPreset.Fortress);
            Assert.AreEqual(troopHp * SquadService.PresetHealthScale(FormationPreset.Fortress), Group(false).totalHp, 1e-6, "troop health follows the preset");
            Assert.AreEqual(heroHp * SquadService.PresetHealthScale(FormationPreset.Fortress), Group(true).totalHp, 1e-6, "hero health follows the preset");
            Assert.Less(Group(false).attack, troopAttack, "Fortress trades attack for toughness");

            squad.SetPreset(FormationPreset.Assault);
            Assert.Less(Group(false).totalHp, troopHp, "Assault trades toughness for attack");
            Assert.Greater(Group(false).attack, troopAttack);
            Assert.AreEqual(Group(false).initialCount * Group(false).hpPerUnit, Group(false).totalHp, 1e-6, "total health stays consistent with the per-unit value");
        }
    }
}
