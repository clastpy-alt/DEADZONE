using System;
using System.Collections.Generic;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 03.1: hero data, formulas, experience/level-up rules (cost, double-processing), power and save compatibility.</summary>
    public sealed class HeroTests
    {
        private TestWorld world;
        private HeroDatabase database;
        private HeroManager heroes;
        private int changedCalls;
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        private HeroDefinition MakeHero(string id, Rarity rarity = Rarity.Rare, int attack = 60, int defense = 50, int health = 800, int leadership = 40)
        {
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = id;
            hero.nameKey = "hero." + id;
            hero.descKey = "hero." + id + ".desc";
            hero.rarity = rarity;
            hero.baseAttack = attack;
            hero.baseDefense = defense;
            hero.baseHealth = health;
            hero.baseLeadership = leadership;
            hero.levelGrowth = 0.05f;
            created.Add(hero);
            return hero;
        }

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            database = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(database);
            database.definitions.Add(MakeHero("marcus"));
            database.definitions.Add(MakeHero("raven", Rarity.Epic, 95, 32, 620, 30));
            HeroManager.AddStartingHeroes(world.Data, database);
            changedCalls = 0;
            heroes = new HeroManager(world.Data, database, world.Wallet, () => changedCalls++);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (UnityEngine.Object o in created) UnityEngine.Object.DestroyImmediate(o);
            created.Clear();
        }

        private void FillExperience(string id)
        {
            HeroInstanceData hero = heroes.Get(id);
            hero.experience = HeroRules.XpToNext(hero.level);
        }

        // ---------------------------------------------------------------- formulas

        [Test]
        public void XpAndCosts_GrowWithLevel_AndMaxLevelNeedsNothing()
        {
            Assert.AreEqual(100, HeroRules.XpToNext(1));
            for (int level = 1; level < HeroRules.MaxLevel - 1; level++)
            {
                Assert.Greater(HeroRules.XpToNext(level + 1), HeroRules.XpToNext(level), "xp level " + level);
                Assert.Greater(HeroRules.LevelUpCost(level + 1)[0].amount, HeroRules.LevelUpCost(level)[0].amount, "cost level " + level);
            }
            Assert.AreEqual(0, HeroRules.XpToNext(HeroRules.MaxLevel));
            foreach (ResourceAmount line in HeroRules.LevelUpCost(50)) Assert.Greater(line.amount, 0);
        }

        [Test]
        public void Stats_RiseWithLevelAndStars_AndStayWithinRange()
        {
            HeroDefinition marcus = database.Get("marcus");
            HeroStats l1 = marcus.GetStats(1, 1);
            Assert.AreEqual(60, l1.attack);
            Assert.AreEqual(800, l1.health);
            Assert.Greater(marcus.GetStats(2, 1).attack, l1.attack);
            Assert.Greater(marcus.GetStats(1, 2).defense, l1.defense);
            Assert.AreEqual(marcus.GetStats(HeroRules.MaxLevel, HeroRules.MaxStars).attack, marcus.GetStats(500, 99).attack, "out-of-range values are clamped");
            Assert.Greater(marcus.GetPower(1, 1), 0);
            Assert.Greater(marcus.GetPower(10, 1), marcus.GetPower(1, 1));
        }

        // ---------------------------------------------------------------- ownership and starting heroes

        [Test]
        public void StartingHeroes_AreAddedOnce()
        {
            Assert.AreEqual(2, heroes.Owned.Count);
            Assert.AreEqual(0, HeroManager.AddStartingHeroes(world.Data, database), "second run adds nothing");
            Assert.AreEqual(2, heroes.Owned.Count);
            Assert.AreEqual(1, heroes.Get("marcus").level);
            Assert.AreEqual(1, heroes.Get("marcus").stars);
        }

        [Test]
        public void ExistingHeroProgress_IsNeverReset_WhenStartingHeroesAreAddedAgain()
        {
            heroes.Get("raven").level = 7;
            heroes.Get("raven").experience = 55;
            HeroManager.AddStartingHeroes(world.Data, database);
            Assert.AreEqual(7, heroes.Get("raven").level);
            Assert.AreEqual(55, heroes.Get("raven").experience);
        }

        // ---------------------------------------------------------------- experience

        [Test]
        public void AddExperience_IsCappedAtTheBar_AndIgnoresInvalidAmounts()
        {
            Assert.AreEqual(0, heroes.AddExperience("marcus", 0));
            Assert.AreEqual(0, heroes.AddExperience("marcus", -5));
            Assert.AreEqual(0, heroes.AddExperience("nobody", 50));
            Assert.AreEqual(60, heroes.AddExperience("marcus", 60));
            Assert.AreEqual(40, heroes.AddExperience("marcus", 1000), "only the room left in the bar");
            Assert.AreEqual(100, heroes.Get("marcus").experience);
            Assert.AreEqual(0, heroes.AddExperience("marcus", 10), "a full bar takes nothing");
        }

        // ---------------------------------------------------------------- level up

        [Test]
        public void LevelUp_NeedsFullExperienceBar()
        {
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(HeroActionResult.NotEnoughExperience, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(1, heroes.Get("marcus").level);
            Assert.AreEqual(food, world.Get(ResourceType.Food), "nothing is charged");
            Assert.AreEqual(0, changedCalls);
        }

        [Test]
        public void LevelUp_ChargesExactCost_RaisesLevelByOne_AndEmptiesTheBar()
        {
            FillExperience("marcus");
            List<ResourceAmount> cost = HeroRules.LevelUpCost(1);
            var before = new Dictionary<ResourceType, long>();
            foreach (ResourceAmount line in cost) before[line.type] = world.Get(line.type);

            Assert.AreEqual(HeroActionResult.Success, heroes.TryLevelUp("marcus"));

            Assert.AreEqual(2, heroes.Get("marcus").level);
            Assert.AreEqual(0, heroes.Get("marcus").experience);
            foreach (ResourceAmount line in cost) Assert.AreEqual(before[line.type] - line.amount, world.Get(line.type), line.type.ToString());
            Assert.AreEqual(1, changedCalls, "one change notification (power + save)");
        }

        [Test]
        public void LevelUp_RepeatedCall_CannotChargeOrLevelTwice()
        {
            FillExperience("marcus");
            Assert.AreEqual(HeroActionResult.Success, heroes.TryLevelUp("marcus"));
            long food = world.Get(ResourceType.Food);

            Assert.AreEqual(HeroActionResult.NotEnoughExperience, heroes.TryLevelUp("marcus"), "double tap");
            Assert.AreEqual(HeroActionResult.NotEnoughExperience, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(2, heroes.Get("marcus").level);
            Assert.AreEqual(food, world.Get(ResourceType.Food));
        }

        [Test]
        public void LevelUp_WithoutResources_IsAllOrNothing()
        {
            FillExperience("marcus");
            world.Set(ResourceType.Gold, 0); // food and steel are plentiful, gold missing
            long food = world.Get(ResourceType.Food);
            long steel = world.Get(ResourceType.Steel);

            Assert.AreEqual(HeroActionResult.NotEnoughResources, heroes.TryLevelUp("marcus"));

            Assert.AreEqual(1, heroes.Get("marcus").level);
            Assert.AreEqual(food, world.Get(ResourceType.Food), "no partial payment");
            Assert.AreEqual(steel, world.Get(ResourceType.Steel));
            Assert.AreEqual(HeroRules.XpToNext(1), heroes.Get("marcus").experience, "experience is kept");
            Assert.AreEqual(0, changedCalls);
        }

        [Test]
        public void LevelUp_UnknownOrNotOwnedHero_IsRejected()
        {
            Assert.AreEqual(HeroActionResult.UnknownHero, heroes.TryLevelUp("nobody"));
            HeroDefinition extra = MakeHero("extra");
            extra.startsOwned = false;
            database.definitions.Add(extra);
            Assert.AreEqual(HeroActionResult.NotOwned, heroes.TryLevelUp("extra"));
            Assert.AreEqual(0, heroes.AddExperience("extra", 50), "no experience for a hero that is not owned");
        }

        [Test]
        public void HeadquartersV1_TopLevels_UnlockOfficerLevel150_AndRaiseOnlyTheCap()
        {
            int hq = 29;
            heroes.HeadquartersLevel = () => hq;
            world.Set(ResourceType.Food, 500_000);
            world.Set(ResourceType.Steel, 500_000);
            world.Set(ResourceType.Gold, 500_000);
            HeroInstanceData hero = heroes.Get("marcus");
            hero.level = 145;
            hero.experience = HeroRules.XpToNext(145);
            long powerAtHq29 = heroes.GetPower();
            Assert.AreEqual(145, heroes.LevelCap);
            Assert.AreEqual(HeroActionResult.HeadquartersTooLow, heroes.TryLevelUp("marcus"));

            hq = 30;
            Assert.AreEqual(150, heroes.LevelCap);
            Assert.AreEqual(powerAtHq29, heroes.GetPower(), "a higher HQ raises the cap only; officer stats are not added to combat (DZ-012, design decision pending)");
            Assert.AreEqual(HeroActionResult.Success, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(146, hero.level);

            hero.level = 150;
            hero.experience = 0;
            Assert.AreEqual(HeroActionResult.MaxLevel, heroes.TryLevelUp("marcus"));
        }

        [Test]
        public void HeadquartersLevel_LimitsHeroLevel_FiveLevelsPerHeadquartersLevel()
        {
            int hq = 1;
            heroes.HeadquartersLevel = () => hq;
            Assert.AreEqual(5, heroes.LevelCap);
            Assert.AreEqual(1, HeroRules.LevelCapFor(0), "never below 1");
            Assert.AreEqual(HeroRules.MaxLevel, HeroRules.LevelCapFor(99), "never above the maximum");

            HeroInstanceData hero = heroes.Get("marcus");
            hero.level = 5;
            hero.experience = HeroRules.XpToNext(5);
            long food = world.Get(ResourceType.Food);
            Assert.AreEqual(HeroActionResult.HeadquartersTooLow, heroes.CanLevelUp("marcus"));
            Assert.AreEqual(HeroActionResult.HeadquartersTooLow, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(5, hero.level);
            Assert.AreEqual(food, world.Get(ResourceType.Food), "a refused level-up charges nothing");

            hq = 2;
            Assert.AreEqual(10, heroes.LevelCap);
            Assert.AreEqual(HeroActionResult.Success, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(6, hero.level);
            Assert.AreEqual(2, HeroRules.HeadquartersLevelNeededFor(5), "level 5 needs headquarters 2 to go on");
            Assert.AreEqual(1, HeroRules.HeadquartersLevelNeededFor(1));
        }

        [Test]
        public void MaxLevel_CannotBeExceeded()
        {
            HeroInstanceData hero = heroes.Get("marcus");
            hero.level = HeroRules.MaxLevel;
            Assert.AreEqual(HeroActionResult.MaxLevel, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(0, heroes.AddExperience("marcus", 500));
            Assert.AreEqual(HeroRules.MaxLevel, hero.level);
        }

        // ---------------------------------------------------------------- experience (XP books arrive in PHASE 03.2; here the manager API)

        [Test]
        public void AddExperience_FillsTheBar_NeverOverflows_AndReportsWhatWasGranted()
        {
            long need = HeroRules.XpToNext(1);
            Assert.AreEqual(40, heroes.AddExperience("marcus", 40));
            Assert.AreEqual(need - 40, heroes.AddExperience("marcus", 5000), "only the missing part is granted");
            Assert.AreEqual(need, heroes.Get("marcus").experience);
            Assert.AreEqual(0, heroes.AddExperience("marcus", 10), "a full bar takes nothing");
            Assert.AreEqual(0, heroes.AddExperience("marcus", -5));
        }

        [Test]
        public void FullLoop_ExperienceThenLevelUp_ReachesLevelTwo()
        {
            heroes.AddExperience("marcus", HeroRules.XpToNext(1));
            Assert.AreEqual(HeroActionResult.Success, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(2, heroes.Get("marcus").level);
            Assert.AreEqual(0, heroes.Get("marcus").experience);
        }

        // ---------------------------------------------------------------- power

        [Test]
        public void HeroPower_IsPartOfTheTotalCombatPower()
        {
            PowerBreakdown without = PlayerPower.Calculate(world.Data, world.Database);
            Assert.AreEqual(0, without.heroes);

            PlayerPower.Register(heroes);
            PlayerPower.Register(heroes); // never counted twice
            PowerBreakdown with = PlayerPower.Calculate(world.Data, world.Database);

            Assert.AreEqual(heroes.GetPower(), with.heroes);
            Assert.Greater(with.heroes, 0);
            Assert.AreEqual(without.Total + with.heroes, with.Total);
        }

        [Test]
        public void LevelUp_RaisesHeroPower()
        {
            long before = heroes.GetPower();
            FillExperience("raven");
            Assert.AreEqual(HeroActionResult.Success, heroes.TryLevelUp("raven"));
            Assert.Greater(heroes.GetPower(), before);
        }

        // ---------------------------------------------------------------- save compatibility

        [Test]
        public void HeroProgress_SurvivesSerialization()
        {
            FillExperience("marcus");
            heroes.TryLevelUp("marcus");
            heroes.AddExperience("marcus", 33);

            PlayerData loaded = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            HeroInstanceData marcus = loaded.heroes.Find(h => h.heroId == "marcus");
            Assert.IsNotNull(marcus);
            Assert.AreEqual(2, marcus.level);
            Assert.AreEqual(33, marcus.experience);
            Assert.AreEqual(2, loaded.heroes.Count);
        }

        [Test]
        public void OldSaveJson_WithoutHeroes_LoadsWithAnEmptyList_AndStartingHeroesCanBeAdded()
        {
            var old = new PlayerData { playerId = "old", playerName = "Old", commanderLevel = 3 };
            string json = JsonUtility.ToJson(old);
            json = System.Text.RegularExpressions.Regex.Replace(json, ",\"heroes\":\\[\\]", string.Empty);
            StringAssert.DoesNotContain("heroes", json, "test precondition: a version 2 payload has no heroes field");

            PlayerData loaded = JsonUtility.FromJson<PlayerData>(json);
            Assert.IsNotNull(loaded.heroes);
            Assert.AreEqual(0, loaded.heroes.Count);
            SaveMigration.Migrate(loaded, 2, TestWorld.StartTime);
            Assert.AreEqual(3, loaded.commanderLevel, "other data is untouched");
            Assert.AreEqual(2, HeroManager.AddStartingHeroes(loaded, database));
        }

        [Test]
        public void Sanitize_ClampsBrokenHeroValues_AndRemovesDuplicates()
        {
            var data = new PlayerData { playerId = "x", playerName = "X" };
            data.heroes.Add(new HeroInstanceData { heroId = "marcus", level = 500, stars = 9, experience = 999999 });
            data.heroes.Add(new HeroInstanceData { heroId = "marcus", level = 2 });
            data.heroes.Add(new HeroInstanceData { heroId = "", level = 2 });
            data.heroes.Add(null);
            data.heroes.Add(new HeroInstanceData { heroId = "raven", level = -4, stars = 0, experience = -9 });

            SaveMigration.Sanitize(data, TestWorld.StartTime);

            Assert.AreEqual(2, data.heroes.Count);
            HeroInstanceData marcus = data.heroes.Find(h => h.heroId == "marcus");
            Assert.AreEqual(HeroRules.MaxLevel, marcus.level);
            Assert.AreEqual(HeroRules.MaxStars, marcus.stars);
            Assert.AreEqual(0, marcus.experience, "no bar at the maximum level");
            HeroInstanceData raven = data.heroes.Find(h => h.heroId == "raven");
            Assert.AreEqual(1, raven.level);
            Assert.AreEqual(1, raven.stars);
            Assert.AreEqual(0, raven.experience);
        }

        [Test]
        public void SaveService_RoundTripsHeroProgress()
        {
            string directory = Path.Combine(Path.GetTempPath(), "deadzone-hero-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var service = new SaveService(directory) { Clock = world.Clock };
                world.Data.heroes.Find(h => h.heroId == "raven").level = 9;
                service.Save(world.Data);

                SaveService.LoadResult result = service.Load(world.Config);
                Assert.AreEqual(SaveService.LoadOutcome.Loaded, result.Outcome);
                Assert.AreEqual(9, result.Data.heroes.Find(h => h.heroId == "raven").level);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        // ---------------------------------------------------------------- data validation

        [Test]
        public void Database_Validation_FindsDuplicatesAndBadData()
        {
            Assert.AreEqual(0, database.Validate().Count);

            database.definitions.Add(MakeHero("marcus"));
            HeroDefinition bad = MakeHero("bad", Rarity.Common, 0);
            database.definitions.Add(bad);
            List<string> problems = database.Validate();
            Assert.IsTrue(problems.Exists(p => p.Contains("duplicate heroId")));
            Assert.IsTrue(problems.Exists(p => p.Contains("base stats")));
            Assert.IsTrue(problems.Exists(p => p.Contains("rarity")));
        }

        [Test]
        public void HeroTexts_ExistInBothLanguages()
        {
            foreach (string key in new[] { "hero.marcus", "hero.raven", "hero.viktor", "hero.class.infantry", "hero.class.sniper", "hero.class.heavy",
                "heroes.title", "heroes.levelup", "heroes.xpbook", "ability.rally_cry", "ability.headshot.desc", "ability.armor_plating.desc" })
            {
                Assert.IsTrue(Loc.Has(key), key);
            }
            foreach (string key in Loc.FindIncompleteKeys()) Assert.Fail("incomplete translation: " + key);
        }
    }
}
