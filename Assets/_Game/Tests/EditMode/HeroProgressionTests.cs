using System;
using System.Collections.Generic;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    public sealed class HeroProgressionTests
    {
        private sealed class Clock : IGameClock
        {
            public long UtcNowSeconds { get; set; } = 864000L;
        }

        private readonly List<UnityEngine.Object> assets = new List<UnityEngine.Object>();
        private GameConfig gameConfig;
        private HeroProgressionConfig config;
        private HeroDatabase database;
        private ItemDatabase items;
        private Clock clock;
        private PlayerData player;
        private HeroManager heroes;
        private InventoryService inventory;
        private ResourceWallet wallet;
        private HeroProgressionService service;
        private int rankRoll;
        private Action notify;

        [SetUp]
        public void SetUp()
        {
            gameConfig = Make<GameConfig>();
            config = Make<HeroProgressionConfig>();
            database = Make<HeroDatabase>();
            items = Make<ItemDatabase>();
            clock = new Clock();
            rankRoll = 0;
            notify = null;
            DefineHero("marcus", Rarity.Rare, true);
            DefineHero("nyx", Rarity.Epic);
            DefineHero("engineer", Rarity.Legendary);
            DefineHero("mira", Rarity.Mythic);
            DefineItem(HeroProgressionService.TicketId);
            DefineItem(HeroProgressionService.AbilityBookId);
            player = PlayerData.CreateNew(gameConfig, clock.UtcNowSeconds);
            HeroManager.AddStartingHeroes(player, database);
            Bind(player);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object asset in assets) UnityEngine.Object.DestroyImmediate(asset);
            assets.Clear();
        }

        [Test]
        public void RecruitingAnUnownedHeroConsumesOneTicketAndAddsOneHero()
        {
            rankRoll = 60;
            inventory.Add(HeroProgressionService.TicketId, 1);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, false, out var rewards));
            Assert.AreEqual("nyx", rewards[0].hero.heroId);
            Assert.Zero(rewards[0].shards);
            Assert.AreEqual(1, heroes.Get("nyx").stars);
            Assert.Zero(service.Tickets);
        }

        [Test]
        public void TenRecruitmentsOnlyUnlockOnceAndConvertNineDuplicates()
        {
            rankRoll = 99;
            inventory.Add(HeroProgressionService.TicketId, 10);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(10, false, out var rewards));
            Assert.AreEqual(10, rewards.Count);
            Assert.Zero(rewards[0].shards);
            Assert.AreEqual(9 * config.RankOf(Rarity.Mythic).duplicateShards, service.Shards("mira"));
            Assert.AreEqual(2, heroes.Owned.Count);
            Assert.Zero(service.Tickets);
        }

        [Test]
        public void InsufficientTicketsLeaveInventoryAndHeroesUnchanged()
        {
            inventory.Add(HeroProgressionService.TicketId, 1);
            Assert.AreEqual(HeroProgressionResult.NoTickets, service.TryRecruit(10, false, out var rewards));
            Assert.IsEmpty(rewards);
            Assert.AreEqual(1, service.Tickets);
            Assert.AreEqual(1, heroes.Owned.Count);
        }

        [Test]
        public void DuplicateThatCannotFitInInventoryDoesNotConsumeTickets()
        {
            inventory.Add(HeroProgressionService.TicketId, 10);
            ItemDefinition shard = items.Get("shard_marcus");
            shard.maxStack = 93;
            Assert.AreEqual(HeroProgressionResult.InventoryFull, service.TryRecruit(10, false, out var rewards));
            Assert.IsEmpty(rewards);
            Assert.AreEqual(10, service.Tickets);
            Assert.Zero(service.Shards("marcus"));
        }

        [Test]
        public void UnlockingWithShardsChecksBalanceBeforeSpending()
        {
            int cost = service.UnlockCost(database.Get("nyx"));
            inventory.Add("shard_nyx", cost - 1);
            Assert.AreEqual(HeroProgressionResult.NoShards, service.TryUnlock("nyx"));
            Assert.AreEqual(cost - 1, service.Shards("nyx"));
            Assert.IsNull(heroes.Get("nyx"));
            inventory.Add("shard_nyx", 1);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryUnlock("nyx"));
            Assert.AreEqual(HeroProgressionResult.AlreadyOwned, service.TryUnlock("nyx"));
            Assert.AreEqual(1, heroes.Get("nyx").stars);
            Assert.Zero(service.Shards("nyx"));
        }

        [Test]
        public void StarUpgradeCostsOwnShardsAndIncreasesStatsAndPower()
        {
            long power = heroes.GetPower("marcus");
            int health = heroes.GetStats("marcus").health;
            inventory.Add("shard_nyx", 100);
            Assert.AreEqual(HeroProgressionResult.NoShards, service.TryRaiseStar("marcus", 1));
            inventory.Add("shard_marcus", 100);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRaiseStar("marcus", 1));
            Assert.AreEqual(2, heroes.Get("marcus").stars);
            Assert.Greater(heroes.GetPower("marcus"), power);
            Assert.Greater(heroes.GetStats("marcus").health, health);
            Assert.AreEqual(100 - config.StarCost(1), service.Shards("marcus"));
            Assert.AreEqual(100, service.Shards("nyx"));
            Assert.AreEqual(HeroProgressionResult.Stale, service.TryRaiseStar("marcus", 1));
            Assert.AreEqual(2, heroes.Get("marcus").stars);
        }

        [Test]
        public void MaximumStarsNeverSpendShards()
        {
            heroes.Get("marcus").stars = HeroRules.MaxStars;
            inventory.Add("shard_marcus", 1000);
            Assert.AreEqual(HeroProgressionResult.MaxStars, service.TryRaiseStar("marcus", HeroRules.MaxStars));
            Assert.AreEqual(1000, service.Shards("marcus"));
        }

        [Test]
        public void SkillRespectsStarsHeroLevelFundsAndMaximum()
        {
            HeroInstanceData hero = heroes.Get("marcus");
            long gold = wallet.Get(ResourceType.Gold);
            Assert.AreEqual(HeroProgressionResult.SkillLocked, service.TryRaiseSkill("marcus", "command", 1));
            hero.stars = 2;
            Assert.AreEqual(HeroProgressionResult.HeroLevelRequired, service.TryRaiseSkill("marcus", "command", 1));
            Assert.AreEqual(gold, wallet.Get(ResourceType.Gold));
            hero.level = 100;
            wallet.TrySpend(ResourceType.Gold, gold);
            Assert.AreEqual(HeroProgressionResult.NoResources, service.TryRaiseSkill("marcus", "command", 1));
            inventory.Add(HeroProgressionService.AbilityBookId, config.SkillBookCost(2) + 5);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRaiseSkill("marcus", "command", 1));
            Assert.AreEqual(2, hero.SkillLevel("command"));
            Assert.Zero(wallet.Get(ResourceType.Gold), "skills spend books, never gold");
            Assert.AreEqual(5, inventory.Count(HeroProgressionService.AbilityBookId));
            Assert.AreEqual(HeroProgressionResult.Stale, service.TryRaiseSkill("marcus", "command", 1));
            hero.skills[0].level = HeroProgressionConfig.MaxSkillLevel;
            long remaining = wallet.Get(ResourceType.Gold);
            Assert.AreEqual(HeroProgressionResult.MaxSkill, service.TryRaiseSkill("marcus", "command", HeroProgressionConfig.MaxSkillLevel));
            Assert.AreEqual(remaining, wallet.Get(ResourceType.Gold));
        }

        [Test]
        public void SkillPublishesOnlyAfterBooksAndSavedLevelAgree()
        {
            HeroInstanceData hero = heroes.Get("marcus");
            hero.stars = 2;
            hero.level = 10;
            inventory.Add(HeroProgressionService.AbilityBookId, config.SkillBookCost(2));
            int notifications = 0;
            notify = () =>
            {
                notifications++;
                Assert.AreEqual(2, hero.SkillLevel("command"));
                Assert.Zero(inventory.Count(HeroProgressionService.AbilityBookId));
                Assert.AreEqual(HeroProgressionResult.Busy, service.TryRaiseSkill("marcus", "command", 2));
            };
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRaiseSkill("marcus", "command", 1));
            Assert.AreEqual(1, notifications);
        }

        [Test]
        public void InvalidBookCostCannotCreateAFreeUpgrade()
        {
            heroes.Get("marcus").stars = 2;
            heroes.Get("marcus").level = 10;
            config.skillBooksPerLevel = 0;
            Assert.AreEqual(HeroProgressionResult.Invalid, service.TryRaiseSkill("marcus", "command", 1));
            Assert.AreEqual(1, heroes.Get("marcus").SkillLevel("command"));
        }

        [Test]
        public void DailyRecruitmentCannotRepeatUntilNextUtcDay()
        {
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, true, out var rewards));
            Assert.AreEqual(config.RankOf(Rarity.Rare).duplicateShards, rewards[0].shards);
            Assert.AreEqual(config.dailyTicketReward, service.Tickets);
            Assert.AreEqual(config.dailyLockedHeroShards, service.Shards("nyx"));
            Assert.AreEqual(HeroProgressionResult.DailyUsed, service.TryRecruit(1, true, out _));
            clock.UtcNowSeconds -= 86400;
            Assert.IsFalse(service.DailyAvailable);
            clock.UtcNowSeconds += 86400 * 2;
            Assert.IsTrue(service.DailyAvailable);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, true, out _));
        }

        [Test]
        public void NestedDrawCannotSpendASecondTime()
        {
            HeroProgressionResult nested = HeroProgressionResult.Invalid;
            notify = () => nested = service.TryRecruit(1, false, out _);
            inventory.Add(HeroProgressionService.TicketId, 2);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, false, out _));
            Assert.AreEqual(HeroProgressionResult.Busy, nested);
            Assert.AreEqual(1, service.Tickets);
        }

        [Test]
        public void MigratedVersionFiveAndSubsequentReloadKeepOldAndNewProgress()
        {
            string folder = Path.Combine(Path.GetTempPath(), "deadzone-recruitment-" + Guid.NewGuid().ToString("N"));
            try
            {
                var saves = new SaveService(folder) { Clock = clock };
                HeroInstanceData original = heroes.Get("marcus");
                original.level = 12;
                original.stars = 3;
                original.experience = 21;
                inventory.Add("shard_marcus", 90);
                inventory.Add(HeroProgressionService.AbilityBookId, config.SkillBookCost(2));
                saves.Save(player);
                string json = File.ReadAllText(saves.MainPath);
                StringAssert.Contains($"\"version\":{SaveService.CurrentVersion}", json);
                File.WriteAllText(saves.MainPath, json.Replace($"\"version\":{SaveService.CurrentVersion}", "\"version\":5"));
                SaveService.LoadResult read = saves.Load(gameConfig);
                Assert.AreEqual(SaveService.LoadOutcome.Loaded, read.Outcome);
                Bind(read.Data);
                Assert.AreEqual(12, heroes.Get("marcus").level);
                Assert.AreEqual(21, heroes.Get("marcus").experience);
                Assert.AreEqual(3, heroes.Get("marcus").stars);
                Assert.AreEqual(90, service.Shards("marcus"));
                Assert.AreEqual(HeroProgressionResult.Success, service.TryRaiseStar("marcus", 3));
                Assert.AreEqual(HeroProgressionResult.Success, service.TryRaiseSkill("marcus", "command", 1));
                Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, true, out _));
                saves.Save(read.Data);
                Bind(saves.Load(gameConfig).Data);
                Assert.AreEqual(4, heroes.Get("marcus").stars);
                Assert.AreEqual(2, heroes.Get("marcus").SkillLevel("command"));
                Assert.AreEqual(90 - config.StarCost(3) + config.RankOf(Rarity.Rare).duplicateShards, service.Shards("marcus"));
                Assert.AreEqual(config.dailyTicketReward, service.Tickets);
                Assert.IsFalse(service.DailyAvailable);
            }
            finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }

        private void Bind(PlayerData data)
        {
            wallet = new ResourceWallet(data, _ => 100000);
            heroes = new HeroManager(data, database, wallet, null) { ProgressionConfig = config };
            inventory = new InventoryService(data, items, wallet, heroes, null, null);
            service = new HeroProgressionService(data, heroes, inventory, wallet, clock, config, () => notify?.Invoke(),
                ceiling => ceiling == 100 ? rankRoll : 0);
        }

        private T Make<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        private void DefineHero(string id, Rarity rank, bool starting = false)
        {
            HeroDefinition hero = Make<HeroDefinition>();
            hero.heroId = id;
            hero.rarity = rank;
            hero.startsOwned = starting;
            hero.abilities.Add(new HeroAbility { abilityId = "command", requiredStars = 2 });
            database.definitions.Add(hero);
            DefineItem("shard_" + id);
        }

        private void DefineItem(string id)
        {
            ItemDefinition item = Make<ItemDefinition>();
            item.itemId = id;
            items.definitions.Add(item);
        }
    }
}
