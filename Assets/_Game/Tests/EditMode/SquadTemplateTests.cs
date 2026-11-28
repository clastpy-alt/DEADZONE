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
    /// <summary>04.2.2 squad templates: a saved layout comes back exactly, adjusts safely when heroes or troops are missing, spends nothing and survives a save.</summary>
    public sealed class SquadTemplateTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private TroopService troops;
        private SquadService squad;
        private readonly List<Object> created = new List<Object>();

        private HeroDefinition MakeHero(string id, HeroClass heroClass)
        {
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = id;
            hero.nameKey = "hero." + id;
            hero.heroClass = heroClass;
            hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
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
            heroDb.definitions.Add(MakeHero("marcus", HeroClass.InfantryCommander));
            heroDb.definitions.Add(MakeHero("raven", HeroClass.Sniper));
            heroDb.definitions.Add(MakeHero("viktor", HeroClass.HeavyWeapons));
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            Wire();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (Object o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        private void Wire()
        {
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
            troops = new TroopService(world.Data, world.Wallet, world.Clock, LevelOf(world), 80, 1, () => { });
            squad = new SquadService(world.Data, heroes, troops, () => { });
        }

        private void Arm(string troopId, long count, CombatRow row)
        {
            troops.AddTroops(troopId, count);
            Assert.AreEqual(SquadResult.Success, squad.SetTroops(troopId, count, row));
        }

        private string Layout() =>
            squad.Squad.preset + "|" + string.Join(",", squad.Squad.heroIds) + "|" + string.Join(",", squad.Squad.slots.Select(s => s.troopId + ":" + s.count + ":" + s.row));

        [Test]
        public void SaveThenLoad_RestoresTheExactLayout_AfterTheSquadWasChanged()
        {
            Assert.AreEqual(SquadResult.Success, squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.Success, squad.AddHero("raven"));
            Arm("recruit_t1", 30, CombatRow.Front);
            Arm("artillery_t1", 20, CombatRow.Back);
            squad.SetPreset(FormationPreset.Assault);
            string saved = Layout();

            Assert.AreEqual(SquadResult.Success, squad.SaveTemplate(0));
            squad.RemoveHero("raven");
            squad.SetPreset(FormationPreset.Fortress);
            squad.SetTroops("recruit_t1", 5, CombatRow.Back);
            squad.SetTroops("artillery_t1", 0, CombatRow.Back);
            Assert.AreNotEqual(saved, Layout());

            SquadService.TemplateLoad load = squad.LoadTemplate(0);
            Assert.AreEqual(SquadResult.Success, load.result);
            Assert.IsFalse(load.Adjusted, "nothing was missing");
            Assert.AreEqual(saved, Layout(), "heroes, formation, troop counts and rows are back");
        }

        [Test]
        public void ATemplateIsASnapshot_LaterSquadEditsDoNotChangeIt_AndSlotsAreIndependent()
        {
            squad.AddHero("marcus");
            Arm("recruit_t1", 10, CombatRow.Front);
            squad.SaveTemplate(0);
            squad.SetTroops("recruit_t1", 10, CombatRow.Back);
            squad.AddHero("viktor");
            squad.SaveTemplate(1);

            SquadTemplateData first = squad.GetTemplate(0), second = squad.GetTemplate(1);
            Assert.AreEqual(1, first.heroIds.Count);
            Assert.AreEqual(2, second.heroIds.Count);
            Assert.AreEqual(CombatRow.Front, first.slots[0].row);
            Assert.AreEqual(CombatRow.Back, second.slots[0].row);
            Assert.IsNull(squad.GetTemplate(2), "an unused slot is empty");
        }

        [Test]
        public void LoadingAdjustsSafely_WhenHeroesOrTroopsAreMissing()
        {
            squad.AddHero("marcus");
            squad.AddHero("raven");
            Arm("recruit_t1", 40, CombatRow.Front);
            squad.SaveTemplate(0);

            world.Data.heroes.RemoveAll(h => h.heroId == "raven");       // the hero is gone
            troops.AddTroops("recruit_t1", -25);                         // casualties since the template was saved
            SquadService.TemplateLoad load = squad.LoadTemplate(0);

            Assert.AreEqual(SquadResult.Success, load.result);
            Assert.IsTrue(load.Adjusted);
            Assert.AreEqual(1, load.heroesSkipped);
            Assert.AreEqual(25, load.troopsCut);
            CollectionAssert.AreEqual(new[] { "marcus" }, squad.Squad.heroIds);
            Assert.AreEqual(15, squad.Squad.slots.Single().count, "counts are cut to the stock");
            Assert.LessOrEqual(squad.TroopCount, squad.Capacity, "the loaded squad is always valid");
        }

        [Test]
        public void LoadingTrimsToCapacity_WhenAHeroIsMissing()
        {
            squad.AddHero("marcus");
            squad.AddHero("raven");
            squad.AddHero("viktor");
            long capacity = squad.Capacity;                               // 3 heroes x 40 leadership x 10 = 1200
            Arm("recruit_t1", capacity, CombatRow.Front);
            squad.SaveTemplate(0);

            world.Data.heroes.RemoveAll(h => h.heroId == "viktor");
            SquadService.TemplateLoad load = squad.LoadTemplate(0);
            Assert.AreEqual(1, load.heroesSkipped);
            Assert.AreEqual(squad.Capacity, squad.TroopCount, "the army shrinks to what two heroes can lead");
            Assert.Greater(load.troopsCut, 0);
        }

        [Test]
        public void SavingAnEmptySquad_LoadingAnEmptySlot_AndBadIndexes_ChangeNothing()
        {
            Assert.AreEqual(SquadResult.EmptyTemplate, squad.SaveTemplate(0), "nothing to save");
            Assert.IsNull(squad.GetTemplate(0));
            squad.AddHero("marcus");
            string before = Layout();
            Assert.AreEqual(SquadResult.EmptyTemplate, squad.LoadTemplate(1).result);
            Assert.AreEqual(SquadResult.InvalidTemplate, squad.LoadTemplate(7).result);
            Assert.AreEqual(SquadResult.InvalidTemplate, squad.SaveTemplate(-1));
            Assert.AreEqual(before, Layout(), "a failed load leaves the squad as it was");
        }

        [Test]
        public void SavingAndLoading_SpendNothing()
        {
            squad.AddHero("marcus");
            Arm("recruit_t1", 12, CombatRow.Front);
            long stock = troops.GetCount("recruit_t1");
            string wallet = string.Join(",", System.Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Select(t => world.Get(t)));
            squad.SaveTemplate(2);
            squad.LoadTemplate(2);
            Assert.AreEqual(stock, troops.GetCount("recruit_t1"));
            Assert.AreEqual(wallet, string.Join(",", System.Enum.GetValues(typeof(ResourceType)).Cast<ResourceType>().Select(t => world.Get(t))));
        }

        [Test]
        public void Templates_SurviveASaveRoundTrip_AndOldSavesWithoutThemStillLoad()
        {
            squad.AddHero("marcus");
            Arm("recruit_t1", 8, CombatRow.Back);
            squad.SaveTemplate(1);

            PlayerData copy = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.IsTrue(copy.squad.templates[1].used);
            Assert.AreEqual("recruit_t1", copy.squad.templates[1].slots[0].troopId);
            Assert.AreEqual(CombatRow.Back, copy.squad.templates[1].slots[0].row);

            string old = JsonUtility.ToJson(new SquadData());
            old = old.Replace(",\"templates\":[]", "");
            SquadData legacy = JsonUtility.FromJson<SquadData>(old);
            Assert.IsNotNull(legacy.templates, "a save written before templates existed gets an empty list");
            Assert.AreEqual(0, legacy.templates.Count);
        }

        [Test]
        public void LoadedTemplate_IsWhatTheBattleUses()
        {
            squad.AddHero("marcus");
            Arm("recruit_t1", 10, CombatRow.Front);
            Arm("artillery_t1", 6, CombatRow.Back);
            squad.SaveTemplate(0);
            List<CombatGroup> expected = squad.BuildCombatGroups();

            squad.RemoveHero("marcus");
            squad.SetTroops("artillery_t1", 0, CombatRow.Back);
            squad.LoadTemplate(0);
            List<CombatGroup> actual = squad.BuildCombatGroups();

            Assert.AreEqual(expected.Count, actual.Count);
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].id, actual[i].id);
                Assert.AreEqual(expected[i].initialCount, actual[i].initialCount);
                Assert.AreEqual(expected[i].row, actual[i].row, "same formation rows in the battle preview");
            }
        }
    }
}
