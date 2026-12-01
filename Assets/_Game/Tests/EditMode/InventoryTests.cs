using System;
using System.Collections.Generic;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.SaveSystem;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests.EditMode
{
    /// <summary>PHASE 03.2: items, the inventory service, item effects (resources, hero XP, construction speedups), save compatibility and safety rules.</summary>
    public sealed class InventoryTests
    {
        private TestWorld world;
        private HeroDatabase heroDb;
        private HeroManager heroes;
        private ItemDatabase items;
        private InventoryService inventory;
        private int changedCalls;
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();

        private ItemDefinition MakeItem(string id, ItemCategory category, ItemEffect effect, long value, ResourceType resource = ResourceType.Food, int maxStack = 999, int starter = 0, Rarity rarity = Rarity.Common)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.itemId = id;
            item.nameKey = "item.name.xpbook";
            item.category = category;
            item.effect = effect;
            item.effectValue = value;
            item.effectResource = resource;
            item.maxStack = maxStack;
            item.starterAmount = starter;
            item.rarity = rarity;
            created.Add(item);
            items.definitions.Add(item);
            return item;
        }

        private HeroDefinition MakeHero(string id)
        {
            var hero = ScriptableObject.CreateInstance<HeroDefinition>();
            hero.heroId = id;
            hero.nameKey = "hero." + id;
            hero.descKey = "hero." + id + ".desc";
            hero.rarity = Rarity.Rare;
            hero.baseAttack = 60; hero.baseDefense = 50; hero.baseHealth = 800; hero.baseLeadership = 40;
            hero.levelGrowth = 0.05f;
            created.Add(hero);
            return hero;
        }

        [SetUp]
        public void SetUp()
        {
            PlayerPower.ClearSources();
            world = TestWorld.Create();
            heroDb = ScriptableObject.CreateInstance<HeroDatabase>();
            created.Add(heroDb);
            heroDb.definitions.Add(MakeHero("marcus"));
            heroDb.definitions.Add(MakeHero("raven"));
            HeroManager.AddStartingHeroes(world.Data, heroDb);
            heroes = new HeroManager(world.Data, heroDb, world.Wallet, null);

            items = ScriptableObject.CreateInstance<ItemDatabase>();
            created.Add(items);
            MakeItem("pack_1000", ItemCategory.ResourcePack, ItemEffect.GrantResource, 1000, ResourceType.Food);
            MakeItem("pack_5000", ItemCategory.ResourcePack, ItemEffect.GrantResource, 5000, ResourceType.Steel);
            MakeItem("xp_100", ItemCategory.HeroXpBook, ItemEffect.HeroExperience, 100);
            MakeItem("xp_500", ItemCategory.HeroXpBook, ItemEffect.HeroExperience, 500);
            MakeItem("speed_1m", ItemCategory.ConstructionSpeedup, ItemEffect.ConstructionSpeedup, 60);
            MakeItem("constr_speedup_1h", ItemCategory.ConstructionSpeedup, ItemEffect.ConstructionSpeedup, 3600);
            MakeItem("research_ph", ItemCategory.ResearchSpeedup, ItemEffect.None, 300);

            changedCalls = 0;
            inventory = new InventoryService(world.Data, items, world.Wallet, heroes, world.Upgrades, () => changedCalls++);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPower.ClearSources();
            world.Cleanup();
            foreach (UnityEngine.Object o in created) UnityEngine.Object.DestroyImmediate(o);
            created.Clear();
        }

        // ---------------------------------------------------------------- add / remove

        [Test]
        public void Add_RespectsTheStackLimit_AndRejectsBadInput()
        {
            Assert.AreEqual(500, inventory.Add("pack_1000", 500));
            Assert.AreEqual(499, inventory.Add("pack_1000", 700), "only the room up to maxStack is added");
            Assert.AreEqual(999, inventory.Count("pack_1000"));
            Assert.AreEqual(0, inventory.Add("pack_1000", 1), "full stack");
            Assert.AreEqual(0, inventory.Add("pack_1000", 0));
            Assert.AreEqual(0, inventory.Add("pack_1000", -5));
            Assert.AreEqual(0, inventory.Add("no_such_item", 5));
            Assert.AreEqual(0, inventory.Add(null, 5));
            Assert.AreEqual(999, inventory.Count("pack_1000"));
        }

        [Test]
        public void TryRemove_TakesExactlyTheAmountOrNothing_NeverGoesNegative()
        {
            inventory.Add("xp_100", 3);
            Assert.IsFalse(inventory.TryRemove("xp_100", 4));
            Assert.AreEqual(3, inventory.Count("xp_100"));
            Assert.IsFalse(inventory.TryRemove("xp_100", 0));
            Assert.IsFalse(inventory.TryRemove("xp_100", -1));
            Assert.IsFalse(inventory.TryRemove("xp_500", 1), "not owned");
            Assert.IsTrue(inventory.TryRemove("xp_100", 3));
            Assert.AreEqual(0, inventory.Count("xp_100"));
            Assert.AreEqual(0, world.Data.inventory.Count, "an empty stack is removed");
        }

        // ---------------------------------------------------------------- starter items / save

        [Test]
        public void StarterItems_AreGivenExactlyOnce()
        {
            items.definitions.Find(i => i.itemId == "xp_100").starterAmount = 10;
            items.definitions.Find(i => i.itemId == "pack_1000").starterAmount = 2;

            Assert.AreEqual(2, InventoryService.AddStarterItems(world.Data, items));
            Assert.IsTrue(world.Data.starterItemsReceived);
            Assert.AreEqual(10, inventory.Count("xp_100"));

            Assert.AreEqual(0, InventoryService.AddStarterItems(world.Data, items), "second call gives nothing");
            Assert.AreEqual(10, inventory.Count("xp_100"));
            Assert.AreEqual(2, inventory.Count("pack_1000"));

            // Using items does not make the game give them again after a reload.
            inventory.TryRemove("xp_100", 10);
            PlayerData reloaded = JsonUtility.FromJson<PlayerData>(JsonUtility.ToJson(world.Data));
            Assert.AreEqual(0, InventoryService.AddStarterItems(reloaded, items));
            Assert.IsTrue(reloaded.inventory.TrueForAll(s => s.itemId != "xp_100"));
        }

        [Test]
        public void StarterItems_AreNotUsedUp_WhenTheItemDatabaseIsEmpty()
        {
            var empty = ScriptableObject.CreateInstance<ItemDatabase>();
            created.Add(empty);
            Assert.AreEqual(0, InventoryService.AddStarterItems(world.Data, empty));
            Assert.IsFalse(world.Data.starterItemsReceived, "the one-time grant is kept for when the data exists");

            items.definitions.Find(i => i.itemId == "xp_100").starterAmount = 3;
            Assert.AreEqual(1, InventoryService.AddStarterItems(world.Data, items));
            Assert.AreEqual(3, inventory.Count("xp_100"));
        }

        [Test]
        public void OldSaveJson_WithoutInventory_LoadsAndGetsTheStarterItemsOnce()
        {
            var old = new PlayerData { playerId = "old", playerName = "Old" };
            string json = JsonUtility.ToJson(old);
            json = json.Replace(",\"inventory\":[]", string.Empty).Replace("\"starterItemsReceived\":false,", string.Empty).Replace(",\"starterItemsReceived\":false", string.Empty);
            Assert.IsFalse(json.Contains("inventory"), "test precondition: the old JSON has no inventory");

            PlayerData loaded = JsonUtility.FromJson<PlayerData>(json);
            SaveMigration.Migrate(loaded, 3, TestWorld.StartTime);
            Assert.IsNotNull(loaded.inventory);
            Assert.AreEqual(0, loaded.inventory.Count);
            Assert.IsFalse(loaded.starterItemsReceived);

            items.definitions.Find(i => i.itemId == "xp_100").starterAmount = 4;
            InventoryService.AddStarterItems(loaded, items);
            InventoryService.AddStarterItems(loaded, items);
            Assert.AreEqual(4, loaded.inventory.Find(s => s.itemId == "xp_100").amount);
        }

        [Test]
        public void Sanitize_RepairsBrokenInventories_WithoutLosingItems()
        {
            world.Data.inventory = new List<InventoryItemData>
            {
                null,
                new InventoryItemData { itemId = "", amount = 5 },
                new InventoryItemData { itemId = "xp_100", amount = 4 },
                new InventoryItemData { itemId = "xp_100", amount = 6 },
                new InventoryItemData { itemId = "pack_1000", amount = -7 },
                new InventoryItemData { itemId = "future_item", amount = 3 }
            };
            SaveMigration.Sanitize(world.Data, TestWorld.StartTime);

            Assert.AreEqual(2, world.Data.inventory.Count);
            Assert.AreEqual(10, world.Data.inventory.Find(s => s.itemId == "xp_100").amount, "duplicates are merged, not dropped");
            Assert.AreEqual(3, world.Data.inventory.Find(s => s.itemId == "future_item").amount, "unknown ids are kept");
            Assert.IsNull(world.Data.inventory.Find(s => s.itemId == "pack_1000"), "negative amounts do not survive");
        }

        [Test]
        public void SaveService_RoundTripsTheInventory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "deadzone-inventory-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var service = new SaveService(directory) { Clock = world.Clock };
                inventory.Add("xp_500", 7);
                world.Data.starterItemsReceived = true;
                service.Save(world.Data);

                SaveService.LoadResult result = service.Load(world.Config);
                Assert.AreEqual(SaveService.LoadOutcome.Loaded, result.Outcome);
                Assert.AreEqual(7, result.Data.inventory.Find(s => s.itemId == "xp_500").amount);
                Assert.IsTrue(result.Data.starterItemsReceived);
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        // ---------------------------------------------------------------- resource packs

        [Test]
        public void ResourcePack_AddsToTheWallet_AndConsumesItems()
        {
            inventory.Add("pack_1000", 5);
            changedCalls = 0; // count only the notifications of the use itself
            long food = world.Get(ResourceType.Food);

            ItemUseOutcome outcome = inventory.TryUse("pack_1000", 3, null);
            Assert.IsTrue(outcome.Success);
            Assert.AreEqual(3000, outcome.effect);
            Assert.AreEqual(food + 3000, world.Get(ResourceType.Food));
            Assert.AreEqual(2, inventory.Count("pack_1000"));
            Assert.AreEqual(1, changedCalls);
        }

        [Test]
        public void ResourcePack_WithoutStorageRoom_IsRejected_AndNothingIsLost()
        {
            world.Config.defaultResourceCapacity = 10_500;
            world.Set(ResourceType.Food, 10_000);
            inventory.Add("pack_1000", 2);

            Assert.AreEqual(0, inventory.MaxUsable("pack_1000", null), "500 free is less than one pack");
            ItemUseOutcome outcome = inventory.TryUse("pack_1000", 1, null);
            Assert.AreEqual(ItemUseResult.StorageFull, outcome.result);
            Assert.AreEqual(2, inventory.Count("pack_1000"));
            Assert.AreEqual(10_000, world.Get(ResourceType.Food));
        }

        [Test]
        public void ResourcePack_MaxUsable_NeverWastesResources()
        {
            world.Config.defaultResourceCapacity = 13_500;
            world.Set(ResourceType.Food, 10_000);
            inventory.Add("pack_1000", 9);

            Assert.AreEqual(3, inventory.MaxUsable("pack_1000", null));
            Assert.AreEqual(ItemUseResult.QuantityTooHigh, inventory.TryUse("pack_1000", 4, null).result);
            Assert.AreEqual(9, inventory.Count("pack_1000"), "nothing consumed by the rejected call");
            Assert.IsTrue(inventory.TryUse("pack_1000", 3, null).Success);
            Assert.AreEqual(13_000, world.Get(ResourceType.Food));
        }

        // ---------------------------------------------------------------- generic safety

        [Test]
        public void Use_RejectsBadQuantitiesAndUnknownItems_WithoutSideEffects()
        {
            inventory.Add("pack_1000", 2);
            changedCalls = 0; // only the rejected calls below are counted
            long food = world.Get(ResourceType.Food);

            Assert.AreEqual(ItemUseResult.InvalidQuantity, inventory.TryUse("pack_1000", 0, null).result);
            Assert.AreEqual(ItemUseResult.InvalidQuantity, inventory.TryUse("pack_1000", -3, null).result);
            Assert.AreEqual(ItemUseResult.NotEnoughItems, inventory.TryUse("pack_1000", 3, null).result);
            Assert.AreEqual(ItemUseResult.UnknownItem, inventory.TryUse("ghost", 1, null).result);
            Assert.AreEqual(ItemUseResult.NotOwned, inventory.TryUse("xp_100", 1, "marcus").result);
            Assert.AreEqual(2, inventory.Count("pack_1000"));
            Assert.AreEqual(food, world.Get(ResourceType.Food));
            Assert.AreEqual(0, changedCalls);
        }

        [Test]
        public void UsingTheLastItemTwice_CannotDuplicateOrGoNegative()
        {
            inventory.Add("pack_1000", 1);
            long food = world.Get(ResourceType.Food);

            Assert.IsTrue(inventory.TryUse("pack_1000", 1, null).Success);
            Assert.AreEqual(ItemUseResult.NotOwned, inventory.TryUse("pack_1000", 1, null).result);
            Assert.AreEqual(food + 1000, world.Get(ResourceType.Food), "paid out exactly once");
            Assert.AreEqual(0, inventory.Count("pack_1000"));
        }

        [Test]
        public void ItemsOfSystemsThatDoNotExistYet_CannotBeUsed()
        {
            inventory.Add("research_ph", 3);
            ItemUseOutcome outcome = inventory.TryUse("research_ph", 1, null);
            Assert.AreEqual(ItemUseResult.NotUsable, outcome.result);
            Assert.AreEqual(3, inventory.Count("research_ph"));
            Assert.AreEqual(0, inventory.MaxUsable("research_ph", null));
        }

        // ---------------------------------------------------------------- hero XP books

        [Test]
        public void XpBook_GivesExperienceToTheChosenHero()
        {
            inventory.Add("xp_100", 4);
            Assert.AreEqual(ItemUseResult.NoTarget, inventory.TryUse("xp_100", 1, null).result);
            Assert.AreEqual(ItemUseResult.InvalidTarget, inventory.TryUse("xp_100", 1, "nobody").result);
            Assert.AreEqual(4, inventory.Count("xp_100"), "failed attempts consume nothing");

            ItemUseOutcome outcome = inventory.TryUse("xp_100", 1, "raven");
            Assert.IsTrue(outcome.Success);
            Assert.AreEqual(100, outcome.effect);
            Assert.AreEqual(100, heroes.Get("raven").experience);
            Assert.AreEqual(0, heroes.Get("marcus").experience, "other heroes are untouched");
            Assert.AreEqual(3, inventory.Count("xp_100"));
        }

        [Test]
        public void XpBook_FillsTheBarOnly_AndAFullBarRejectsFurtherBooks()
        {
            inventory.Add("xp_500", 3);
            // Level 1 needs 100: one book is enough (the surplus is wasted), a second book must be refused.
            Assert.AreEqual(1, inventory.MaxUsable("xp_500", "marcus"));
            Assert.AreEqual(ItemUseResult.QuantityTooHigh, inventory.TryUse("xp_500", 2, "marcus").result);
            ItemUseOutcome first = inventory.TryUse("xp_500", 1, "marcus");
            Assert.IsTrue(first.Success);
            Assert.AreEqual(HeroRules.XpToNext(1), first.effect, "only the missing experience is reported");
            Assert.AreEqual(HeroRules.XpToNext(1), heroes.Get("marcus").experience);

            Assert.AreEqual(ItemUseResult.TargetFull, inventory.TryUse("xp_500", 1, "marcus").result);
            Assert.AreEqual(2, inventory.Count("xp_500"), "a full bar does not consume books");
        }

        [Test]
        public void XpBook_ThenLevelUp_WorksEndToEnd()
        {
            inventory.Add("xp_100", 1);
            Assert.IsTrue(inventory.TryUse("xp_100", 1, "marcus").Success);
            Assert.AreEqual(HeroActionResult.Success, heroes.TryLevelUp("marcus"));
            Assert.AreEqual(2, heroes.Get("marcus").level);
        }

        [Test]
        public void XpBook_MaxLevelHero_CannotTakeExperience()
        {
            heroes.Get("marcus").level = HeroRules.MaxLevel;
            inventory.Add("xp_100", 1);
            Assert.AreEqual(ItemUseResult.TargetFull, inventory.TryUse("xp_100", 1, "marcus").result);
            Assert.AreEqual(1, inventory.Count("xp_100"));
        }

        [Test]
        public void BestXpBook_IsTheBiggestThatFitsCompletely_ElseTheSmallest_ElseNull()
        {
            Assert.IsNull(inventory.GetBestXpBook("marcus"), "no books owned");
            Assert.AreEqual(ItemUseResult.NotOwned, inventory.UseBestXpBook("marcus").result);

            inventory.Add("xp_100", 2);
            inventory.Add("xp_500", 1);
            Assert.AreEqual("xp_100", inventory.GetBestXpBook("marcus").itemId, "level 1 needs 100: the 500 book would waste 400");

            heroes.Get("marcus").level = 5; // needs 100 + 50*4 + 2*16 = 332
            Assert.AreEqual("xp_100", inventory.GetBestXpBook("marcus").itemId, "500 does not fit into 332, 100 wastes nothing");
            heroes.Get("marcus").level = 12; // needs 100 + 550 + 242 = 892
            Assert.AreEqual("xp_500", inventory.GetBestXpBook("marcus").itemId, "500 fits completely");
            heroes.Get("marcus").experience = 880; // 12 missing: nothing fits, the smallest book is used
            Assert.AreEqual("xp_100", inventory.GetBestXpBook("marcus").itemId);

            Assert.IsTrue(inventory.UseBestXpBook("marcus").Success);
            Assert.AreEqual(1, inventory.Count("xp_100"));
            Assert.AreEqual(1, inventory.Count("xp_500"));
        }

        [Test]
        public void XpBooks_MaxUsable_NeverWastesMoreThanTheLastBook()
        {
            inventory.Add("xp_100", 20);
            heroes.Get("marcus").level = 12; // 892 missing
            Assert.AreEqual(8, inventory.MaxUsable("xp_100", "marcus"), "8 books fit completely, the 9th would waste 8 XP");
            Assert.AreEqual(ItemUseResult.QuantityTooHigh, inventory.TryUse("xp_100", 9, "marcus").result);
            Assert.AreEqual(20, inventory.Count("xp_100"), "the refused call consumed nothing");
            Assert.IsTrue(inventory.TryUse("xp_100", 8, "marcus").Success);
            Assert.AreEqual(800, heroes.Get("marcus").experience);
            Assert.AreEqual(1, inventory.MaxUsable("xp_100", "marcus"), "92 missing: one last book may overshoot");
        }

        [Test]
        public void XpBooks_AreNeverConsumedAtTheMaxLevel_OrWithAFullBar()
        {
            inventory.Add("xp_100", 3);
            inventory.Add("xp_500", 3);
            heroes.Get("marcus").level = HeroRules.MaxLevel;
            Assert.IsNull(inventory.GetBestXpBook("marcus"));
            Assert.AreEqual(0, inventory.MaxUsable("xp_100", "marcus"));
            Assert.AreEqual(ItemUseResult.TargetFull, inventory.UseBestXpBook("marcus").result);
            Assert.AreEqual(ItemUseResult.TargetFull, inventory.TryUse("xp_500", 1, "marcus").result);

            heroes.Get("raven").experience = HeroRules.XpToNext(1);
            Assert.IsNull(inventory.GetBestXpBook("raven"));
            Assert.AreEqual(ItemUseResult.TargetFull, inventory.UseBestXpBook("raven").result);
            Assert.AreEqual(3, inventory.Count("xp_100"));
            Assert.AreEqual(3, inventory.Count("xp_500"));
        }

        // ---------------------------------------------------------------- construction speedups

        [Test]
        public void ConstructionSpeedup_NeedsARunningJob()
        {
            inventory.Add("speed_1m", 3);
            Assert.AreEqual(ItemUseResult.NoTarget, inventory.TryUse("speed_1m", 1, null).result);
            Assert.AreEqual(ItemUseResult.InvalidTarget, inventory.TryUse("speed_1m", 1, TestWorld.Farm).result, "no job is running");
            Assert.AreEqual(3, inventory.Count("speed_1m"));
        }

        [Test]
        public void ConstructionSpeedup_ShortensTheRunningJob()
        {
            Assert.AreEqual(UpgradeBlockReason.None, world.Upgrades.TryStartUpgrade(TestWorld.Farm));
            ConstructionJobData job = world.Upgrades.GetJob(TestWorld.Farm);
            job.endUtc += 600; // make sure the job is clearly longer than the speedups used below
            long before = world.Upgrades.RemainingSeconds(job);
            Assert.Greater(before, 600);

            inventory.Add("speed_1m", 5);
            ItemUseOutcome outcome = inventory.TryUse("speed_1m", 2, TestWorld.Farm);
            Assert.IsTrue(outcome.Success);
            Assert.AreEqual(120, outcome.effect);
            Assert.AreEqual(before - 120, world.Upgrades.RemainingSeconds(job));
            Assert.AreEqual(3, inventory.Count("speed_1m"));
        }

        [Test]
        public void ConstructionSpeedup_NeverWastesItems_AndCompletesTheJob()
        {
            world.Upgrades.TryStartUpgrade(TestWorld.Farm);
            long remaining = world.Upgrades.RemainingSeconds(world.Upgrades.GetJob(TestWorld.Farm));
            int needed = (int)((remaining + 59) / 60);

            inventory.Add("speed_1m", needed + 10);
            Assert.AreEqual(needed, inventory.MaxUsable("speed_1m", TestWorld.Farm));
            Assert.AreEqual(ItemUseResult.QuantityTooHigh, inventory.TryUse("speed_1m", needed + 1, TestWorld.Farm).result);
            Assert.AreEqual(needed + 10, inventory.Count("speed_1m"), "the rejected call consumed nothing");

            int levelBefore = world.Buildings.GetInstance(TestWorld.Farm).level;
            Assert.IsTrue(inventory.TryUse("speed_1m", needed, TestWorld.Farm).Success);
            Assert.IsNull(world.Upgrades.GetJob(TestWorld.Farm), "the job is finished");
            Assert.AreEqual(levelBefore + 1, world.Buildings.GetInstance(TestWorld.Farm).level);
            Assert.AreEqual(10, inventory.Count("speed_1m"));

            // The job is gone: another item is refused and kept.
            Assert.AreEqual(ItemUseResult.InvalidTarget, inventory.TryUse("speed_1m", 1, TestWorld.Farm).result);
            Assert.AreEqual(10, inventory.Count("speed_1m"));
        }

        // ---------------------------------------------------------------- data

        [Test]
        public void Database_Validation_FindsDuplicatesAndBadData()
        {
            Assert.AreEqual(0, items.Validate().Count);

            ItemDefinition duplicate = MakeItem("xp_100", ItemCategory.HeroXpBook, ItemEffect.HeroExperience, 100);
            Assert.IsTrue(items.Validate().Exists(p => p.Contains("duplicate")), "duplicate id");
            items.definitions.Remove(duplicate);

            ItemDefinition broken = MakeItem("broken", ItemCategory.HeroXpBook, ItemEffect.HeroExperience, 0);
            Assert.IsTrue(items.Validate().Exists(p => p.Contains("effectValue")), "usable item without value");
            items.definitions.Remove(broken);

            ItemDefinition wrongCategory = MakeItem("wrong", ItemCategory.Equipment, ItemEffect.GrantResource, 10);
            Assert.IsTrue(items.Validate().Exists(p => p.Contains("outside")), "effect in the wrong category");
        }

        [Test]
        public void ItemNames_AreBuiltFromTheirNumbers_InBothLanguages()
        {
            Language previous = Loc.Current;
            try
            {
                var pack = ScriptableObject.CreateInstance<ItemDefinition>();
                created.Add(pack);
                pack.itemId = "p";
                pack.nameKey = "item.name.pack";
                pack.category = ItemCategory.ResourcePack;
                pack.effect = ItemEffect.GrantResource;
                pack.effectResource = ResourceType.Steel;
                pack.effectValue = 5000;

                Loc.SetLanguage(Language.Turkish);
                StringAssert.Contains("5.000", pack.GetName());
                StringAssert.Contains("Çelik", pack.GetName());
                Loc.SetLanguage(Language.English);
                StringAssert.Contains("5.000", pack.GetName());
                StringAssert.Contains("Steel", pack.GetName());

                var speedup = items.definitions.Find(i => i.itemId == "constr_speedup_1h");
                StringAssert.Contains("1s", speedup.GetName());
            }
            finally { Loc.SetLanguage(previous); }
        }

        [Test]
        public void InventoryTexts_ExistInBothLanguages()
        {
            foreach (string key in new[] { "inventory.title", "inventory.use", "inventory.use.multi", "inventory.max", "inventory.reason.notusable", "item.cat.resource",
                "item.cat.special", "item.rarity.common", "item.rarity.mythic", "item.name.pack", "item.name.xpbook", "item.name.construction", "item.desc.locked", "heroes.xpbook" })
            {
                Assert.IsTrue(Loc.Has(key), key);
            }
            foreach (string key in Loc.FindIncompleteKeys()) Assert.Fail("incomplete translation: " + key);
        }
    }
}
