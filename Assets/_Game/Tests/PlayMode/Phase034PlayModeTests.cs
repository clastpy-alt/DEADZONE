using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Heroes;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    public sealed class Phase034PlayModeTests
    {
        private sealed class Clock : IGameClock { public long UtcNowSeconds => 1700000000L; }
        private string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "deadzone-playmode34-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(folder, new Clock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [UnityTest]
        public IEnumerator BaseShowsLockedHeroesOddsAndDailyRecruitmentResults()
        {
            yield return LoadBase();
            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            Assert.IsTrue(panel.HasProgressionView);
            Assert.AreEqual(6, Game.HeroDb.definitions.Count);
            Assert.AreEqual(0, Game.HeroDb.Validate().Count);
            Assert.AreEqual(0, Game.ItemDb.Validate().Count);
            HeroesPanel.Open();
            yield return null;

            HeroCardTile[] rows = panel.GetComponentsInChildren<HeroCardTile>();
            Assert.AreEqual(6, rows.Length);
            Assert.AreEqual(3, Game.Heroes.Owned.Count);
            Assert.IsTrue(ContainsText(rows.Single(row => ContainsText(row, "Mira")),
                string.Format(Loc.T("recruit.shards"), 0, Game.HeroProgression.UnlockCost(Game.HeroDb.Get("mira")))), "a locked card shows its shard progress");

            ButtonNamed(panel, "RecruitButton").onClick.Invoke();
            Assert.IsTrue(ContainsText(panel, Loc.T("recruit.odds")));
            Assert.IsFalse(ButtonWithLabel(panel, "recruit.ten").interactable);
            ButtonWithLabel(panel, "recruit.daily").onClick.Invoke();
            Assert.IsTrue(ContainsText(panel, Loc.T("recruit.results")));
            Assert.AreEqual(Game.HeroProgression.Config.dailyTicketReward, Game.HeroProgression.Tickets);
            Assert.IsFalse(Game.HeroProgression.DailyAvailable);
        }

        [UnityTest]
        public IEnumerator LockedHeroCanBeUnlockedFromItsRosterEntryUsingShards()
        {
            yield return LoadBase();
            HeroDefinition mira = Game.HeroDb.Get("mira");
            Game.Inventory.Add("shard_mira", Game.HeroProgression.UnlockCost(mira));
            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            HeroesPanel.Open();
            yield return null;
            panel.GetComponentsInChildren<HeroCardTile>().Single(row => ContainsText(row, "Mira")).Button.onClick.Invoke();
            ButtonWithLabel(panel, "recruit.unlock").onClick.Invoke();
            Assert.IsNotNull(Game.Heroes.Get("mira"));
            Assert.Zero(Game.HeroProgression.Shards("mira"));
            Assert.IsTrue(ButtonNamed(panel, "ProgressionButton").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator StarAndSkillViewsUpgradeAndSaveTheSelectedHero()
        {
            yield return LoadBase();
            HeroInstanceData hero = Game.Heroes.Get("marcus");
            hero.level = 12;
            Game.Inventory.Add("shard_marcus", Game.HeroProgression.Config.StarCost(1));
            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            HeroesPanel.Open();
            yield return null;
            panel.GetComponentsInChildren<HeroCardTile>().Single(row => ContainsText(row, "Marcus")).Button.onClick.Invoke();
            Assert.IsNotNull(HeroPreviewScreen.Current, "an owned hero card opens the full-screen detail");
            HeroPreviewScreen.Close();
            panel.SendMessage("ShowDetail", "marcus");       // the window's own stars/skills view is still reachable from its detail
            ButtonNamed(panel, "ProgressionButton").onClick.Invoke();
            long power = Game.Heroes.GetPower("marcus");
            ButtonWithLabel(panel, "hero.star.raise").onClick.Invoke();
            Assert.Greater(Game.Heroes.GetPower("marcus"), power);
            Assert.AreEqual(2, hero.stars);
            ButtonWithLabel(panel, "hero.skill").onClick.Invoke();
            Assert.IsTrue(ContainsText(panel, Loc.T("ability.rally_cry")));
            ButtonWithLabel(panel, "hero.skill.raise").onClick.Invoke();
            Assert.AreEqual(2, hero.SkillLevel("rally_cry"));
            Assert.AreEqual(2, Game.Saves.Load(Game.Config).Data.heroes.Find(entry => entry.heroId == "marcus").SkillLevel("rally_cry"));
        }

        private static IEnumerator LoadBase()
        {
            yield return SceneManager.LoadSceneAsync(SceneNames.Base);
            yield return null;
        }

        private static Button ButtonNamed(HeroesPanel panel, string buttonName) =>
            panel.GetComponentsInChildren<Button>().Single(button => button.name == buttonName);

        private static Button ButtonWithLabel(HeroesPanel panel, string key) =>
            panel.GetComponentsInChildren<Button>().First(button => button.GetComponentInChildren<TMP_Text>()?.text == Loc.T(key));

        private static bool ContainsText(Component view, string text) =>
            view.GetComponentsInChildren<TMP_Text>().Any(label => label.text.Contains(text));
    }
}
