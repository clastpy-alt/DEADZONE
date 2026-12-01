using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Heroes;
using Deadzone.Inventory;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>PHASE 03.2: the inventory in the real Base scene - panel, starting items, item effects and persistence.</summary>
    public sealed class Phase032PlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private TestClock clock;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-playmode32-" + Guid.NewGuid().ToString("N"));
            clock = new TestClock();
            Game.ResetForTests(saveDirectory, clock);
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator LoadBase()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            Assert.IsNotNull(load, "Base scene is not in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator BaseScene_HasTheInventoryPanel_StarterItems_AndTheInventoryFeatureIsUnlocked()
        {
            yield return LoadBase();
            Assert.IsTrue(FeatureRouter.IsAvailable(HudFeature.Inventory), "Inventory button is unlocked");
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<InventoryPanel>(FindObjectsInactive.Include),
                "InventoryPanel is part of the Base scene (run Tools > DEADZONE > Setup Phase 03.2 (Inventory))");
            Assert.IsTrue(Game.Player.starterItemsReceived);
            Assert.Greater(Game.Inventory.Count("xp_book_100"), 0);
            Assert.Greater(Game.Inventory.Count("res_food_1000"), 0);
            Assert.Greater(Game.Inventory.Count("constr_speedup_1m"), 0);
            Assert.AreEqual(0, Game.ItemDb.Validate().Count, "item data is valid");
        }

        [UnityTest]
        public IEnumerator InventoryPanel_OpensFromTheHudRouter_AndClosesAgain()
        {
            yield return LoadBase();
            var panel = UnityEngine.Object.FindAnyObjectByType<InventoryPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(panel);

            FeatureRouter.Open(HudFeature.Inventory);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(panel.gameObject.activeInHierarchy, "panel is shown");

            var window = panel.transform.Find("Window");
            Assert.IsNotNull(window);
            var close = window.Find("CloseButton").GetComponent<Button>();
            Assert.AreEqual(Vector2.one, ((RectTransform)close.transform).anchorMax);
            var cardLabels = panel.GetComponentsInChildren<InventoryCardView>();
            Assert.IsTrue(Array.Exists(cardLabels, card => Array.Exists(card.GetComponentsInChildren<TMP_Text>(),
                label => label.gameObject.name == "Amount" && label.text.StartsWith("+", StringComparison.Ordinal) && label.text.Contains("×"))));
            close.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(panel.gameObject.activeInHierarchy, "panel is hidden after Close");
        }

        [UnityTest]
        public IEnumerator ItemEffects_WorkInTheRealGame_AndPlaceholdersStayLocked()
        {
            yield return LoadBase();

            long steel = Game.Wallet.Get(ResourceType.Steel);
            int packs = Game.Inventory.Count("res_steel_1000");
            Assert.IsTrue(Game.Inventory.TryUse("res_steel_1000", 1, null).Success);
            Assert.AreEqual(steel + 1000, Game.Wallet.Get(ResourceType.Steel));
            Assert.AreEqual(packs - 1, Game.Inventory.Count("res_steel_1000"));

            long xp = Game.Heroes.Get("marcus").experience;
            Assert.IsTrue(Game.Inventory.UseBestXpBook("marcus").Success, "the hero screen's XP book button");
            Assert.Greater(Game.Heroes.Get("marcus").experience, xp);

            // 2026-12-01: research_speedup_5m is a real speed-up now; use a still-locked placeholder instead.
            int count = Game.Inventory.Count("barrier_8h");
            Assert.Greater(count, 0, "placeholder item exists in the starter set");
            Assert.AreEqual(ItemUseResult.NotUsable, Game.Inventory.TryUse("barrier_8h", 1, null).result);
            Assert.AreEqual(count, Game.Inventory.Count("barrier_8h"));
        }

        [UnityTest]
        public IEnumerator ConstructionSpeedup_ShortensTheRealQueue()
        {
            yield return LoadBase();
            Assert.AreEqual(UpgradeBlockReason.None, Game.Upgrades.TryStartUpgrade("food_farm"));
            var job = Game.Upgrades.GetJob("food_farm");
            long before = Game.Upgrades.RemainingSeconds(job);

            int items = Game.Inventory.Count("constr_speedup_1m");
            ItemUseOutcome outcome = Game.Inventory.TryUse("constr_speedup_1m", 1, "food_farm");
            Assert.IsTrue(outcome.Success);
            Assert.AreEqual(items - 1, Game.Inventory.Count("constr_speedup_1m"));
            Assert.LessOrEqual(Game.Upgrades.RemainingSeconds(job), Math.Max(0, before - 60));
        }

        [UnityTest]
        public IEnumerator Inventory_SurvivesSaveAndReload_AndStarterItemsAreNotGivenAgain()
        {
            yield return LoadBase();
            int books = Game.Inventory.Count("xp_book_500");
            Assert.IsTrue(Game.Inventory.TryUse("xp_book_500", 1, "raven").Success);
            Game.Save(true);

            Game.ResetForTests(saveDirectory, clock);
            yield return LoadBase();

            Assert.AreEqual(books - 1, Game.Inventory.Count("xp_book_500"), "no new starter items after a reload");
            Assert.IsTrue(Game.Player.starterItemsReceived);
            Assert.AreEqual(3, Game.Player.heroes.Count);
        }

        [UnityTest]
        public IEnumerator HeroesPanel_XpBookButton_IsEnabledOnlyWithBooks()
        {
            yield return LoadBase();
            Assert.IsNotNull(Game.Inventory.GetBestXpBook("marcus"));

            // Remove every XP book: the hero screen has nothing to use.
            foreach (string id in new[] { "xp_book_100", "xp_book_500", "xp_book_1000" }) Game.Inventory.TryRemove(id, Game.Inventory.Count(id));
            Assert.IsNull(Game.Inventory.GetBestXpBook("marcus"));
            Assert.AreEqual(ItemUseResult.NotOwned, Game.Inventory.UseBestXpBook("marcus").result);
            Assert.AreEqual(0, Game.Heroes.Get("marcus").experience);
        }
    }
}
