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
    /// <summary>DZ-012 (option A + C: HQ army command bonus on troops) and DZ-022 (rarity share of hero growth above level 100).</summary>
    public sealed class OfficerCommandAndLateGrowthTests
    {
        // ---------------------------------------------------------------- DZ-012 command bonus

        [Test]
        public void CommandBonus_IsTenPercentAtHq30_AndGrowsWithHq()
        {
            Assert.AreEqual(1.0, HeadquartersProgression.CommandAttackScale(0), 1e-9, "no HQ = no bonus");
            Assert.AreEqual(1.0, HeadquartersProgression.CommandDefenseScale(0), 1e-9);
            Assert.AreEqual(1.10, HeadquartersProgression.CommandAttackScale(30), 1e-9);
            Assert.AreEqual(1.10, HeadquartersProgression.CommandDefenseScale(30), 1e-9);
            Assert.AreEqual(1.10, HeadquartersProgression.CommandAttackScale(35), 1e-9, "legacy HQ 31-35 keep the HQ 30 bonus");
            Assert.That(HeadquartersProgression.CommandAttackScale(1), Is.InRange(1.0, 1.01), "HQ 1 is almost nothing");
            for (int hq = 2; hq <= 30; hq++)
            {
                Assert.GreaterOrEqual(HeadquartersProgression.CommandAttackScale(hq), HeadquartersProgression.CommandAttackScale(hq - 1), "attack at HQ " + hq);
                Assert.GreaterOrEqual(HeadquartersProgression.CommandDefenseScale(hq), HeadquartersProgression.CommandDefenseScale(hq - 1), "defense at HQ " + hq);
            }
        }

        [Test]
        public void SquadTroops_GetTheCommandBonus_HeroesDoNot()
        {
            PlayerPower.ClearSources();
            TestWorld world = TestWorld.Create();
            var heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            try
            {
                foreach (ResourceType t in new[] { ResourceType.Food, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Energy })
                    world.Set(t, 100_000);
                hero.heroId = "marcus";
                hero.nameKey = "hero.marcus";
                hero.heroClass = HeroClass.InfantryCommander;
                hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
                heroDb.definitions.Add(hero);
                HeroManager.AddStartingHeroes(world.Data, heroDb);
                var heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
                var troops = new TroopService(world.Data, world.Wallet, world.Clock, _ => 1, 80, 1, () => { });
                var squad = new SquadService(world.Data, heroes, troops, () => { });
                TroopDefinition troop = TroopCatalog.All.First(d => d.active && d.tier == 1);
                troops.AddTroops(troop.troopId, 10);
                Assert.AreEqual(SquadResult.Success, squad.SetTroops(troop.troopId, 10, CombatRow.Front));
                Assert.That(squad.AddHero("marcus"), Is.EqualTo(SquadResult.Success).Or.EqualTo(SquadResult.AlreadyInSquad));

                var plain = squad.BuildCombatGroups();
                squad.HeadquartersLevel = () => 30;
                var commanded = squad.BuildCombatGroups();

                CombatGroup troopBefore = plain.Single(g => !g.isHero), troopAfter = commanded.Single(g => !g.isHero);
                Assert.AreEqual(troopBefore.attack * 1.10, troopAfter.attack, 1e-6);
                Assert.AreEqual(troopBefore.defense * 1.10, troopAfter.defense, 1e-6);
                CombatGroup heroBefore = plain.Single(g => g.isHero), heroAfter = commanded.Single(g => g.isHero);
                Assert.AreEqual(heroBefore.attack, heroAfter.attack, 1e-9, "the hero's own stats are not scaled (keeps the rarity balance)");
                Assert.AreEqual(heroBefore.defense, heroAfter.defense, 1e-9);
            }
            finally
            {
                PlayerPower.ClearSources();
                world.Cleanup();
                Object.DestroyImmediate(hero);
                Object.DestroyImmediate(heroDb);
            }
        }

        // ---------------------------------------------------------------- DZ-022 late growth

        private static HeroDefinition Hero(Rarity rarity)
        {
            var h = ScriptableObject.CreateInstance<HeroDefinition>();
            h.rarity = rarity;
            h.baseAttack = 100; h.baseDefense = 100; h.baseHealth = 1000; h.baseLeadership = 100;
            h.levelGrowth = 0.06f;
            h.starBonus = 0.2f;
            return h;
        }

        /// <summary>The gameplay path (rarity share), stars 5, starBonus 0.2 to match the explicit-share comparisons.</summary>
        private static int Attack(HeroDefinition h, int level) => HeroRules.StatsFor(h, level, 5).attack;

        [Test]
        public void LateGrowth_UpToLevel100_IsUnchangedForEveryRarity()
        {
            foreach (Rarity r in new[] { Rarity.Rare, Rarity.Epic, Rarity.Legendary, Rarity.Mythic })
            {
                HeroDefinition h = Hero(r);
                try
                {
                    foreach (int level in new[] { 1, 50, 100 })
                        Assert.AreEqual(HeroRules.StatsFor(h, level, 5, 0.2f, 1.0).attack, Attack(h, level), r + " level " + level);
                }
                finally { Object.DestroyImmediate(h); }
            }
        }

        [Test]
        public void LateGrowth_FollowsRarity_Above100()
        {
            HeroDefinition rare = Hero(Rarity.Rare), epic = Hero(Rarity.Epic), legendary = Hero(Rarity.Legendary), mythic = Hero(Rarity.Mythic);
            try
            {
                Assert.AreEqual(Attack(rare, 100), Attack(rare, 150), "R stats stop at level 100");
                int epicGain = Attack(epic, 150) - Attack(epic, 100), mythicGain = Attack(mythic, 150) - Attack(mythic, 100);
                Assert.Greater(epicGain, 0);
                Assert.AreEqual(mythicGain / 2.0, epicGain, 1.0, "SR keeps half of the late growth");
                Assert.GreaterOrEqual(Attack(legendary, 150) - Attack(legendary, 100), epicGain, "SSR keeps at least the SR share");
                Assert.AreEqual(HeroRules.StatsFor(mythic, 150, 5, 0.2f, 1.0).attack, Attack(mythic, 150), "UR keeps the full growth");
                foreach (HeroDefinition h in new[] { rare, epic, legendary, mythic })
                    for (int level = 101; level <= HeroRules.MaxLevel; level++)
                        Assert.GreaterOrEqual(Attack(h, level), Attack(h, level - 1), h.rarity + " never loses stats on level-up");
            }
            finally
            {
                foreach (Object o in new Object[] { rare, epic, legendary, mythic }) Object.DestroyImmediate(o);
            }
        }
    }
}
