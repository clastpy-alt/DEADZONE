using System.Linq;
using Deadzone.Alliance;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Progress;
using Deadzone.SaveSystem;
using Deadzone.Shop;
using Deadzone.Troops;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>Battle Chip sources: the daily VIP chest from VIP 3, every daily quest, and the alliance shop. Amounts are design seeds fixed here.</summary>
    public sealed class BattleChipSourceTests
    {
        private const long Day = 86400;
        private TestWorld world;
        private ProgressTracker tracker;
        private Deadzone.Inventory.InventoryService questInventory;

        private QuestService NewQuests()
        {
            var quests = new QuestService(world.Data, tracker, () => world.Clock.Now, () => { });
            quests.Inventory = questInventory;
            return quests;
        }

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            world.Set(ResourceType.BattleChip, 0);
            ProgressTracker.Ensure(world.Data);
            if (world.Data.shop == null) world.Data.shop = new ShopSaveData();
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            var itemDb = ScriptableObject.CreateInstance<Deadzone.Inventory.ItemDatabase>();
            itemDb.definitions.Add(new Deadzone.Inventory.ItemDefinition
            {
                itemId = Deadzone.Heroes.HeroProgressionService.AbilityBookId,
                maxStack = 9999
            });
            questInventory = new Deadzone.Inventory.InventoryService(world.Data, itemDb, world.Wallet, null, world.Upgrades, () => { });
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        // ---------------------------------------------------------------- VIP

        [TestCase(0, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 10)]
        [TestCase(5, 10)]
        [TestCase(6, 20)]
        [TestCase(8, 20)]
        [TestCase(9, 30)]
        [TestCase(11, 30)]
        [TestCase(12, 40)]
        [TestCase(20, 40)]
        public void Vip_ChestChipsFollowTheLevelSteps(int level, long chips) => Assert.AreEqual(chips, VipService.BattleChipsForLevel(level));

        [Test]
        public void Vip_ChestPaysTheChipsOncePerDay_AndNothingBelowVip3()
        {
            var vip = new VipService(world.Data, tracker, () => world.Clock.Now, () => { });
            try
            {
                vip.AddExperience(VipService.ExperienceFor(2) - vip.Experience);
                Assert.IsFalse(vip.ChestRewards().Any(r => r.type == ResourceType.BattleChip), "VIP 2 has no chips line");
                Assert.AreEqual(VipClaimResult.Success, vip.ClaimChest());
                Assert.AreEqual(0, world.Get(ResourceType.BattleChip));

                world.Clock.Advance(Day);
                vip.AddExperience(VipService.ExperienceFor(6) - vip.Experience);
                Assert.AreEqual(VipClaimResult.Success, vip.ClaimChest());
                Assert.AreEqual(20, world.Get(ResourceType.BattleChip), "VIP 6 pays 20");
                Assert.AreEqual(VipClaimResult.AlreadyClaimed, vip.ClaimChest());
                Assert.AreEqual(20, world.Get(ResourceType.BattleChip), "a second claim the same day pays nothing");

                world.Clock.Advance(Day);
                Assert.AreEqual(VipClaimResult.Success, vip.ClaimChest());
                Assert.AreEqual(40, world.Get(ResourceType.BattleChip), "the next day pays again");
            }
            finally { vip.Dispose(); }
        }

        // ---------------------------------------------------------------- quests

        [Test]
        public void EveryDailyQuest_PaysFiveChipsBesidesItsOwnReward_AndNoOtherCategoryDoes()
        {
            foreach (QuestDefinition quest in QuestCatalog.All)
            {
                long chips = quest.rewards.Where(r => r.type == ResourceType.BattleChip).Sum(r => r.amount);
                if (quest.category == QuestCategory.Daily)
                {
                    Assert.AreEqual(QuestCatalog.DailyBattleChips, chips, quest.id);
                    Assert.AreEqual(5, chips);
                    Assert.GreaterOrEqual(quest.rewards.Count, 2, quest.id + " keeps its own reward");
                }
                else Assert.AreEqual(0, chips, quest.id);
            }
        }

        [Test]
        public void ClaimingADailyQuest_GrantsTheChipsOnce_PerQuestAndDay()
        {
            var quests = NewQuests();
            QuestDefinition quest = QuestCatalog.Get("daily_battles");
            quests.Refresh(); // the game records today's baseline at start-up, before progress is earned
            tracker.Add(StatKeys.BattlesWon, quest.target);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("daily_battles"));
            Assert.AreEqual(5, world.Get(ResourceType.BattleChip));
            Assert.AreEqual(QuestClaimResult.AlreadyClaimed, quests.Claim("daily_battles"));
            Assert.AreEqual(5, world.Get(ResourceType.BattleChip));

            world.Clock.Advance(Day);
            quests.View(quest); // the new day's baseline is taken when the quest is first looked at
            tracker.Add(StatKeys.BattlesWon, quest.target);
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("daily_battles"), "daily quests restart");
            Assert.AreEqual(10, world.Get(ResourceType.BattleChip));
        }

        // ---------------------------------------------------------------- alliance shop

        [Test]
        public void AllianceShop_SellsTenChipsForCreditsWithinTheDailyLimit()
        {
            AllianceShopItem item = AllianceService.ShopItems.First(i => i.id == "battlechip");
            Assert.AreEqual(ResourceType.BattleChip, item.resource);
            Assert.AreEqual(10, item.amount);
            Assert.AreEqual(120, item.creditCost);
            Assert.AreEqual(5, item.dailyLimit);

            var heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            try
            {
                var heroes = new HeroManager(world.Data, heroDb, world.Wallet, () => { });
                var troops = new TroopService(world.Data, world.Wallet, world.Clock, t => 1, 80, 1, () => { });
                var squad = new SquadService(world.Data, heroes, troops, () => { });
                var hospital = new HospitalService(world.Data, troops, world.Wallet, world.Clock, () => 0, 80, 1, () => { });
                var battles = new BattleService(world.Data, squad, troops, hospital, heroes, world.Wallet, world.Clock, t => 1, () => { });
                var alliance = new AllianceService(new AllianceContext
                {
                    data = world.Data, wallet = world.Wallet, tracker = tracker, now = () => world.Clock.Now, onChanged = () => { }, battles = battles,
                    addItem = (id, n) => n, troopCount = troops.GetCount, changeTroops = troops.AddTroops, injure = hospital.ReceiveCasualties, research = _ => 1.0,
                    applyAid = (kind, target, seconds) => true, hasJob = (kind, target) => true
                });
                Assert.AreEqual(AllianceResult.Success, alliance.Create("Chip Corps", "chp"));
                world.Set(ResourceType.AllianceCredits, 1000);

                for (int i = 0; i < 5; i++) Assert.AreEqual(AllianceResult.Success, alliance.Buy("battlechip"), "purchase " + (i + 1));
                Assert.AreEqual(50, world.Get(ResourceType.BattleChip), "5 purchases x 10 chips");
                Assert.AreEqual(1000 - 5 * 120, world.Get(ResourceType.AllianceCredits), "credits paid exactly");
                Assert.AreEqual(AllianceResult.DailyLimit, alliance.Buy("battlechip"));
                Assert.AreEqual(50, world.Get(ResourceType.BattleChip), "the refused purchase changes nothing");

                world.Set(ResourceType.AllianceCredits, 10);
                world.Clock.Advance(Day);
                Assert.AreEqual(AllianceResult.CannotAfford, alliance.Buy("battlechip"));
                Assert.AreEqual(50, world.Get(ResourceType.BattleChip));
            }
            finally { Object.DestroyImmediate(heroDb); }
        }

        [Test]
        public void AllianceShopItem_HasNamesInBothLanguages()
        {
            Deadzone.Data.Language previous = Deadzone.Core.Loc.Current;
            try
            {
                foreach (Deadzone.Data.Language language in new[] { Deadzone.Data.Language.Turkish, Deadzone.Data.Language.English })
                {
                    Deadzone.Core.Loc.SetLanguage(language);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(Deadzone.Core.Loc.T("alliance.shop.battlechip")), language.ToString());
                }
            }
            finally { Deadzone.Core.Loc.SetLanguage(previous); }
        }
    }
}
