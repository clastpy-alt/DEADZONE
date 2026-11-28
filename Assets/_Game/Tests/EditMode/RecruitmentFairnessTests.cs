using System;
using System.Collections.Generic;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.SaveSystem;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>
    /// 03.4.3 recruitment fairness on the SHIPPED data: the shown odds are the real odds, every promised rarity has heroes, a large seeded
    /// sample matches the odds, and a player who only plays the free daily draw can unlock the whole roster within a known number of days.
    /// </summary>
    public sealed class RecruitmentFairnessTests
    {
        private sealed class Clock : IGameClock
        {
            public long UtcNowSeconds { get; set; } = 864000L;
        }

        private HeroProgressionConfig config;
        private HeroDatabase heroDb;
        private ItemDatabase items;
        private GameConfig gameConfig;

        [SetUp]
        public void SetUp()
        {
            config = HeroProgressionConfig.Load();
            heroDb = HeroDatabase.Load();
            items = ItemDatabase.Load();
            gameConfig = GameConfig.Load();
        }

        private HeroProgressionService NewService(Clock clock, Func<int, int> roll, out PlayerData player, out InventoryService inventory, out HeroManager heroes)
        {
            player = PlayerData.CreateNew(gameConfig, clock.UtcNowSeconds);
            HeroManager.AddStartingHeroes(player, heroDb);
            var wallet = new ResourceWallet(player, _ => 1_000_000);
            heroes = new HeroManager(player, heroDb, wallet, null) { ProgressionConfig = config };
            inventory = new InventoryService(player, items, wallet, heroes, null, null);
            return new HeroProgressionService(player, heroes, inventory, wallet, clock, config, () => { }, roll);
        }

        // ---------------------------------------------------------------- shown odds = real odds

        [Test]
        public void ShippedOdds_AreTheDocumentedOnes_AndRewardsGrowWithRarity()
        {
            var weights = config.ranks.ToDictionary(r => r.rarity, r => r.weight);
            Assert.AreEqual(60, weights[Rarity.Rare]);
            Assert.AreEqual(30, weights[Rarity.Epic]);
            Assert.AreEqual(9, weights[Rarity.Legendary]);
            Assert.AreEqual(1, weights[Rarity.Mythic]);
            Assert.AreEqual(100, weights.Values.Sum(), "weights add up to exactly 100 %");

            double total = config.ranks.Sum(r => (double)r.weight);
            string shown = string.Join(" ", config.ranks.Select(r => (r.weight / total).ToString("P2", System.Globalization.CultureInfo.InvariantCulture)));
            Assert.AreEqual("60.00 % 30.00 % 9.00 % 1.00 %".Replace(" %", "%"), shown.Replace(" %", "%"), "the panel formats the odds from the same weights the draw uses");

            Rank previous = default;
            bool first = true;
            foreach (var rank in config.ranks.OrderBy(r => (int)r.rarity))
            {
                if (!first)
                {
                    Assert.Greater(rank.duplicateShards, previous.duplicateShards, "rarer duplicates give more shards");
                    Assert.Greater(rank.unlockShards, previous.unlockShards, "rarer heroes cost more shards to unlock");
                }
                previous = new Rank { duplicateShards = rank.duplicateShards, unlockShards = rank.unlockShards };
                first = false;
            }
        }

        private struct Rank { public int duplicateShards, unlockShards; }

        [Test]
        public void EveryPromisedRarityHasHeroes_AndEveryHeroHasAShardItem()
        {
            foreach (var rank in config.ranks.Where(r => r.weight > 0))
                Assert.IsTrue(heroDb.definitions.Any(h => h != null && h.rarity == rank.rarity), rank.rarity + " is in the odds but no hero has it (a draw would fail)");
            Assert.IsNotNull(items.Get(HeroProgressionService.TicketId), "ticket item");
            foreach (HeroDefinition hero in heroDb.definitions)
                Assert.IsNotNull(items.Get(HeroProgressionService.ShardId(hero.heroId)), "shard item of " + hero.heroId);
        }

        // ---------------------------------------------------------------- statistics on the real service

        [Test]
        public void HundredThousandDraws_MatchTheShownOdds()
        {
            var rng = new Random(20261128);
            var counts = new Dictionary<Rarity, int>();
            var heroCounts = new Dictionary<string, int>();
            var clock = new Clock();
            int draws = 0;
            for (int batch = 0; batch < 100; batch++)
            {
                HeroProgressionService service = NewService(clock, rng.Next, out _, out InventoryService inventory, out _);
                inventory.Add(HeroProgressionService.TicketId, 1000);
                for (int i = 0; i < 100; i++)
                {
                    Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(10, false, out IReadOnlyList<RecruitReward> rewards));
                    foreach (RecruitReward reward in rewards)
                    {
                        counts[reward.hero.rarity] = counts.TryGetValue(reward.hero.rarity, out int c) ? c + 1 : 1;
                        heroCounts[reward.hero.heroId] = heroCounts.TryGetValue(reward.hero.heroId, out int h) ? h + 1 : 1;
                        draws++;
                    }
                }
            }
            Assert.AreEqual(100_000, draws);
            double total = config.ranks.Sum(r => (double)r.weight);
            double chiSquare = 0;
            foreach (var rank in config.ranks)
            {
                double expected = rank.weight / total;
                double observed = counts.TryGetValue(rank.rarity, out int n) ? n / (double)draws : 0;
                TestContext.WriteLine($"{rank.rarity}: expected {expected:P2}, observed {observed:P2}");
                Assert.AreEqual(expected, observed, rank.weight >= 30 ? 0.01 : 0.004, rank.rarity.ToString());
                double e = expected * draws;
                chiSquare += (counts[rank.rarity] - e) * (counts[rank.rarity] - e) / e;
            }
            Assert.Less(chiSquare, 16.27, "chi-square with 3 degrees of freedom, p = 0.001");

            // Inside a rarity every hero is equally likely.
            foreach (var group in heroDb.definitions.GroupBy(h => h.rarity))
            {
                int rarityTotal = group.Sum(h => heroCounts.TryGetValue(h.heroId, out int k) ? k : 0);
                if (rarityTotal < 500) continue;
                foreach (HeroDefinition hero in group)
                    Assert.AreEqual(1.0 / group.Count(), heroCounts[hero.heroId] / (double)rarityTotal, 0.03, hero.heroId);
            }
        }

        // ---------------------------------------------------------------- free progression

        [Test]
        public void FreeDailyPlayer_UnlocksTheWholeRosterWithinTwentyDays_EvenWithTheWorstLuck()
        {
            var clock = new Clock();
            // Worst luck: the draw always lands on the most common rarity, the first hero of its pool, and duplicates are never new heroes.
            HeroProgressionService service = NewService(clock, ceiling => 0, out PlayerData player, out _, out HeroManager heroes);

            int days = 0;
            while (heroes.Owned.Count < heroDb.definitions.Count && days < 40)
            {
                days++;
                Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, true, out _), "day " + days);
                foreach (HeroDefinition hero in heroDb.definitions)
                    if (heroes.Get(hero.heroId) == null && service.Shards(hero.heroId) >= service.UnlockCost(hero)) service.TryUnlock(hero.heroId);
                clock.UtcNowSeconds += 86400;
            }
            TestContext.WriteLine($"roster of {heroDb.definitions.Count} unlocked after {days} daily logins");
            Assert.AreEqual(heroDb.definitions.Count, heroes.Owned.Count, "free daily play alone can unlock everyone");
            int slowest = config.ranks.Max(r => (int)Math.Ceiling(r.unlockShards / (double)config.dailyLockedHeroShards));
            Assert.LessOrEqual(days, slowest + 1, "the most expensive hero needs unlockShards / dailyShards days");
            Assert.LessOrEqual(days, 21);
        }

        [Test]
        public void DailyDraw_RefreshesAtUtcMidnight_ToTheSecond()
        {
            var clock = new Clock { UtcNowSeconds = 864000L };               // exactly 00:00:00 UTC
            HeroProgressionService service = NewService(clock, ceiling => 0, out _, out _, out _);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, true, out _));
            clock.UtcNowSeconds = 864000L + 86399;                           // 23:59:59 the same day
            Assert.IsFalse(service.DailyAvailable);
            Assert.AreEqual(HeroProgressionResult.DailyUsed, service.TryRecruit(1, true, out _));
            clock.UtcNowSeconds = 864000L + 86400;                           // 00:00:00 next day
            Assert.IsTrue(service.DailyAvailable);
            Assert.AreEqual(HeroProgressionResult.Success, service.TryRecruit(1, true, out _));
        }
    }
}
