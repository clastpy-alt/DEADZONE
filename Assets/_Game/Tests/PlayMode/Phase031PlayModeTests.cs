using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Economy;
using Deadzone.Heroes;
using Deadzone.SaveSystem;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>PHASE 03.1: heroes in the real Base scene - panel, HUD button, power, persistence and double-processing protection.</summary>
    public sealed class Phase031PlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-playmode31-" + Guid.NewGuid().ToString("N"));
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

        private static void GiveResources()
        {
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType))) Game.Wallet.Add(type, 100000);
        }

        [UnityTest]
        public IEnumerator BaseScene_HasThreeStartingHeroes_AndTheHeroesFeatureIsUnlocked()
        {
            yield return LoadBase();
            Assert.IsTrue(Game.IsInitialized);
            Assert.AreEqual(3, Game.Player.heroes.Count);
            Assert.IsNotNull(Game.Heroes.Get("marcus"));
            Assert.IsNotNull(Game.Heroes.Get("raven"));
            Assert.IsNotNull(Game.Heroes.Get("viktor"));
            Assert.IsTrue(FeatureRouter.IsAvailable(HudFeature.Heroes), "Heroes button is unlocked");
            Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include),
                "HeroesPanel is part of the Base scene (run Tools > DEADZONE > Setup Phase 03.1 (Heroes))");
        }

        [UnityTest]
        public IEnumerator HeroesPanel_OpensFromTheHudRouter_AndClosesAgain()
        {
            yield return LoadBase();
            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(panel);

            FeatureRouter.Open(HudFeature.Heroes);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(panel.gameObject.activeInHierarchy, "panel is shown");

            panel.Hide();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(panel.gameObject.activeInHierarchy, "panel is hidden after Close");
        }

        [UnityTest]
        public IEnumerator HeroPower_IsPartOfTheTotalCombatPower_AndGrowsWithALevelUp()
        {
            yield return LoadBase();
            PowerBreakdown before = PlayerPower.Calculate(Game.Player, Game.BuildingDb);
            Assert.Greater(before.heroes, 0, "heroes contribute power");
            Assert.AreEqual(Game.Heroes.GetPower(), before.heroes);
            Assert.AreEqual(before.Total, Game.Player.combatPower, "the stored total includes the heroes");

            GiveResources();
            long need = HeroRules.XpToNext(1);
            Game.Heroes.AddExperience("marcus", need);
            Assert.AreEqual(HeroActionResult.Success, Game.Heroes.TryLevelUp("marcus"));

            PowerBreakdown after = PlayerPower.Calculate(Game.Player, Game.BuildingDb);
            Assert.Greater(after.heroes, before.heroes);
            Assert.AreEqual(after.Total, Game.Player.combatPower, "total power is refreshed after the level-up");
        }

        [UnityTest]
        public IEnumerator LevelUp_ChargesOnce_AndRejectsASecondCallWithoutAFullBar()
        {
            yield return LoadBase();
            GiveResources();
            Game.Heroes.AddExperience("raven", HeroRules.XpToNext(1));

            long food = Game.Wallet.Get(ResourceType.Food);
            long steel = Game.Wallet.Get(ResourceType.Steel);
            var cost = HeroRules.LevelUpCost(1);

            Assert.AreEqual(HeroActionResult.Success, Game.Heroes.TryLevelUp("raven"));
            HeroActionResult second = Game.Heroes.TryLevelUp("raven");
            Assert.AreEqual(HeroActionResult.NotEnoughExperience, second, "the bar is empty after a level-up");

            long foodSpent = 0, steelSpent = 0;
            foreach (ResourceAmount amount in cost)
            {
                if (amount.type == ResourceType.Food) foodSpent = amount.amount;
                if (amount.type == ResourceType.Steel) steelSpent = amount.amount;
            }
            Assert.AreEqual(food - foodSpent, Game.Wallet.Get(ResourceType.Food), "food charged exactly once");
            Assert.AreEqual(steel - steelSpent, Game.Wallet.Get(ResourceType.Steel), "steel charged exactly once");
            Assert.AreEqual(2, Game.Heroes.Get("raven").level, "level raised by exactly one");
        }

        [UnityTest]
        public IEnumerator HeroProgress_SurvivesSaveAndReload()
        {
            yield return LoadBase();
            GiveResources();
            Game.Heroes.AddExperience("viktor", HeroRules.XpToNext(1));
            Assert.AreEqual(HeroActionResult.Success, Game.Heroes.TryLevelUp("viktor"));
            Game.Save(true);
            long power = Game.Heroes.GetPower();

            // Simulate an app restart: all statics are dropped, the Base scene is loaded again from the same save folder.
            Game.ResetForTests(saveDirectory, clock);
            yield return LoadBase();

            Assert.AreEqual(3, Game.Player.heroes.Count, "starting heroes are not duplicated");
            Assert.AreEqual(2, Game.Heroes.Get("viktor").level);
            Assert.AreEqual(1, Game.Heroes.Get("marcus").level);
            Assert.AreEqual(power, Game.Heroes.GetPower());
        }
    }
}
