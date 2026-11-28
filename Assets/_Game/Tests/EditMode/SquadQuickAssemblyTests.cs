using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>04.2.2 quick squad: the best heroes (different classes first) and troops up to capacity with a branch mix, spending nothing and stable on a second run.</summary>
    public sealed class SquadQuickAssemblyTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private TroopService troops;
        private SquadService squad;
        private readonly List<Object> created = new List<Object>();

        private HeroDefinition MakeHero(string id, HeroClass heroClass, int attack)
        {
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = id;
            hero.nameKey = "hero." + id;
            hero.heroClass = heroClass;
            hero.baseAttack = attack; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
            hero.startsOwned = true;
            created.Add(hero);
            return hero;
        }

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

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            heroDb.definitions.Add(MakeHero("alpha", HeroClass.InfantryCommander, 120));   // strongest
            heroDb.definitions.Add(MakeHero("bravo", HeroClass.InfantryCommander, 110));   // second strongest, same class as alpha
            heroDb.definitions.Add(MakeHero("charlie", HeroClass.Sniper, 70));
            heroDb.definitions.Add(MakeHero("delta", HeroClass.HeavyWeapons, 60));
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private string Layout() =>
            squad.Squad.preset + "|" + string.Join(",", squad.Squad.heroIds) + "|" + string.Join(",", squad.Squad.slots.Select(s => s.troopId + ":" + s.count + ":" + s.row));

        private void Stock(string troopId, long count) => troops.AddTroops(troopId, count);

        [Test]
        public void ThePicks_AreTheStrongestHeroes_OfDifferentClassesFirst()
        {
            squad.AutoAssemble();
            // bravo is stronger than charlie and delta but shares alpha's class, so the three classes win the three places.
            CollectionAssert.AreEquivalent(new[] { "alpha", "charlie", "delta" }, squad.Squad.heroIds);
            Assert.AreEqual(SquadService.SynergyPerExtraClass * 2, squad.SynergyPercent, "three classes give the full synergy bonus");
        }

        [Test]
        public void WhenThereAreFewerClassesThanPlaces_TheStrongestRemainingHeroesFillTheSquad()
        {
            world.Data.heroes.RemoveAll(h => h.heroId == "charlie" || h.heroId == "delta");
            squad.AutoAssemble();
            CollectionAssert.AreEquivalent(new[] { "alpha", "bravo" }, squad.Squad.heroIds);
        }

        [Test]
        public void TroopsFillTheCapacity_AsAMixOfBranches_NeverMoreThanTheStock()
        {
            Stock("recruit_t1", 2000);
            Stock("light_tank_t1", 2000);
            Stock("attack_helicopter_t1", 2000);
            squad.AutoAssemble();

            Assert.AreEqual(squad.Capacity, squad.TroopCount, "the squad is filled to its leadership capacity");
            var byBranch = squad.Squad.slots.GroupBy(s => TroopCatalog.Get(s.troopId).branch).ToDictionary(g => g.Key, g => g.Sum(s => s.count));
            Assert.AreEqual(3, byBranch.Count, "every branch in stock gets a place");
            foreach (SquadSlotData slot in squad.Squad.slots) Assert.LessOrEqual(slot.count, troops.GetCount(slot.troopId));
            Assert.AreEqual(squad.Capacity, byBranch.Values.Sum());
        }

        [Test]
        public void NoBranchTakesMoreThanItsShare_WhileOthersAreStillAvailable()
        {
            Stock("light_tank_t1", 5000);            // by far the strongest per unit and plentiful
            Stock("recruit_t1", 5000);
            Stock("attack_helicopter_t1", 5000);
            squad.AutoAssemble();

            long capacity = squad.Capacity;
            long tanks = squad.Squad.slots.Where(s => TroopCatalog.Get(s.troopId).branch == TroopBranch.Tank).Sum(s => s.count);
            // The first pass caps a branch at 45%; the second pass tops the squad up from the strongest, so a branch may end above 45% only by the
            // room the other branches could not use. With three plentiful branches the cap holds for the first two and the last fills the rest.
            long smallest = squad.Squad.slots.GroupBy(s => TroopCatalog.Get(s.troopId).branch).Min(g => g.Sum(s => s.count));
            Assert.Greater(smallest, 0);
            Assert.LessOrEqual(tanks, (long)System.Math.Ceiling(capacity * SquadService.BranchShareInFirstPass) + capacity / 10, "tanks do not take the whole squad");
        }

        [Test]
        public void StrongestUnitsComeFirst_InsideTheirBranch()
        {
            Stock("recruit_t1", 2000);
            Stock("elite_infantry_t1", 2000);
            squad.AutoAssemble();
            long elite = squad.Squad.slots.Where(s => s.troopId == "elite_infantry_t1").Sum(s => s.count);
            long recruits = squad.Squad.slots.Where(s => s.troopId == "recruit_t1").Sum(s => s.count);
            Assert.GreaterOrEqual(elite, recruits, "the stronger infantry is taken before the weaker one");
        }

        [Test]
        public void RunningItTwice_GivesTheSameSquad_AndTheSecondRunReportsNoChange()
        {
            Stock("recruit_t1", 300);
            Stock("light_tank_t1", 300);
            SquadService.QuickAssembly first = squad.AutoAssemble();
            string layout = Layout();
            SquadService.QuickAssembly second = squad.AutoAssemble();
            Assert.IsTrue(first.changed);
            Assert.IsFalse(second.changed, "nothing left to improve");
            Assert.AreEqual(layout, Layout());
        }

        [Test]
        public void ItReplacesAManualSquad_ButKeepsThePreset_TheTemplatesAndTheStock()
        {
            Stock("recruit_t1", 100);
            squad.AddHero("delta");
            squad.SetTroops("recruit_t1", 5, CombatRow.Back);
            squad.SetPreset(FormationPreset.Fortress);
            squad.SaveTemplate(0);
            long stock = troops.GetCount("recruit_t1");
            string wallet = string.Join(",", System.Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Select(t => world.Get(t)));

            squad.AutoAssemble();

            Assert.AreEqual(FormationPreset.Fortress, squad.Squad.preset, "the formation is the player's choice");
            Assert.IsNotNull(squad.GetTemplate(0), "saved templates are untouched");
            Assert.AreEqual(stock, troops.GetCount("recruit_t1"), "troops are committed, not consumed");
            Assert.AreEqual(wallet, string.Join(",", System.Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Select(t => world.Get(t))));
            Assert.AreEqual(3, squad.Squad.heroIds.Count);
        }

        [Test]
        public void WithoutHeroes_TroopsStillFillTheMinimumCapacity()
        {
            world.Data.heroes.Clear();
            Stock("recruit_t1", 500);
            SquadService.QuickAssembly result = squad.AutoAssemble();
            Assert.AreEqual(0, result.heroes);
            Assert.AreEqual(SquadService.MinCapacity, squad.TroopCount);
        }

        [Test]
        public void WithoutTroops_HeroesAloneAreAValidSquad()
        {
            world.Data.troops.Clear();
            SquadService.QuickAssembly result = squad.AutoAssemble();
            Assert.AreEqual(3, result.heroes);
            Assert.AreEqual(0, squad.TroopCount);
            Assert.IsFalse(squad.IsEmpty);
        }

        [Test]
        public void WithNothingAtAll_TheSquadStaysEmpty_AndNothingBreaks()
        {
            world.Data.heroes.Clear();
            world.Data.troops.Clear();
            SquadService.QuickAssembly result = squad.AutoAssemble();
            Assert.IsFalse(result.changed);
            Assert.IsTrue(squad.IsEmpty);
        }

        [Test]
        public void TheQuickSquad_IsValidForABattle_AndSurvivesASave()
        {
            Stock("recruit_t1", 400);
            Stock("artillery_t1", 400);
            squad.AutoAssemble();
            Assert.LessOrEqual(squad.TroopCount, squad.Capacity);
            Assert.IsNotEmpty(squad.BuildCombatGroups());

            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            CollectionAssert.AreEqual(squad.Squad.heroIds, copy.squad.heroIds);
            CollectionAssert.AreEqual(squad.Squad.slots.Select(s => s.troopId + s.count), copy.squad.slots.Select(s => s.troopId + s.count));
        }
    }
}
