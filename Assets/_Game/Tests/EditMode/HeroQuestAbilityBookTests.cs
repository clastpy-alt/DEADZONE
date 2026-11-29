using Deadzone.Buildings;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.Progress;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>EditMode: daily battle + side march quest claims grant ability books once, no double-claim.</summary>
    public sealed class HeroQuestAbilityBookTests
    {
        private TestWorld world;
        private ProgressTracker tracker;
        private QuestService quests;

        [SetUp]
        public void SetUp()
        {
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            ProgressTracker.Ensure(world.Data);
            tracker = new ProgressTracker(world.Data, world.Wallet, () => { });
            quests = new QuestService(world.Data, tracker, () => world.Clock.Now, () => { });
            var itemDb = ScriptableObject.CreateInstance<ItemDatabase>();
            itemDb.definitions.Add(new ItemDefinition
            {
                itemId = HeroProgressionService.AbilityBookId,
                maxStack = 9999
            });
            quests.Inventory = new InventoryService(world.Data, itemDb, world.Wallet, null, world.Upgrades, () => { });
            quests.Refresh();
        }

        [TearDown]
        public void TearDown()
        {
            tracker.Dispose();
            GameStats.ClearAll();
            PlayerPower.ClearSources();
            world.Cleanup();
        }

        [Test]
        public void Quest_DailyBattlesAndSideMarches_GrantAbilityBooksOnce()
        {
            int before = quests.Inventory.Count(HeroProgressionService.AbilityBookId);
            tracker.Add(StatKeys.BattlesWon, 3);
            Assert.AreEqual(3, QuestService.AbilityBooksFor(QuestCatalog.Get("daily_battles")));
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("daily_battles"));
            Assert.AreEqual(before + 3, quests.Inventory.Count(HeroProgressionService.AbilityBookId));
            Assert.AreEqual(QuestClaimResult.AlreadyClaimed, quests.Claim("daily_battles"));
            Assert.AreEqual(before + 3, quests.Inventory.Count(HeroProgressionService.AbilityBookId));

            tracker.Add(StatKeys.MarchesSent, 5);
            Assert.AreEqual(5, QuestService.AbilityBooksFor(QuestCatalog.Get("side_marches")));
            Assert.AreEqual(QuestClaimResult.Success, quests.Claim("side_marches"));
            Assert.AreEqual(before + 8, quests.Inventory.Count(HeroProgressionService.AbilityBookId));
        }
    }
}