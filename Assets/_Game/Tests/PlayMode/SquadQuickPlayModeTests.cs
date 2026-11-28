using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>04.2.2 in the real squad screen: the Quick Squad button builds the best squad and the hero cards say which abilities are still locked.</summary>
    public sealed class SquadQuickPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-squadquick-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static Button Press(string label) =>
            UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<Button>(true)
                .FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>() != null && b.GetComponentInChildren<TMP_Text>().text == label);

        [UnityTest]
        public IEnumerator QuickSquadButton_BuildsTheBestSquad_AndHeroCardsShowLockedAbilities()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;

            Game.Troops.AddTroops("recruit_t1", 5000);
            Game.Troops.AddTroops("light_tank_t1", 5000);
            Assert.AreEqual(0, Game.Squad.Squad.heroIds.Count);
            MilitaryPanel.Open(MilitaryPanel.Tab.Squad);
            for (int i = 0; i < 3; i++) yield return null;

            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            string allText = string.Join("\n", panel.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
            Assert.IsTrue(allText.Contains(Loc.T("ability.veteran")), "the hero card lists the abilities");
            Assert.IsTrue(allText.Contains("*2"), "an ability that needs 2 stars says so while the hero has 1");

            Assert.IsTrue(allText.Contains(Loc.T("squad.advice.empty")), "an empty squad is told to use Quick Squad");

            Button quick = Press(Loc.T("squad.quick"));
            Assert.IsNotNull(quick, "the Quick Squad button is on the squad tab");
            quick.onClick.Invoke();
            yield return null;

            Assert.AreEqual(SquadService.MaxHeroes, Game.Squad.Squad.heroIds.Count);
            Assert.AreEqual(Game.Squad.Capacity, Game.Squad.TroopCount, "the squad is filled to capacity");
            Assert.AreEqual(5000, Game.Troops.GetCount("recruit_t1"), "no troops were spent");
            Assert.IsNotNull(ToastView.CurrentMessage);

            string afterText = string.Join("\n", UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<TMP_Text>(true).Select(t => t.text));
            Assert.IsFalse(afterText.Contains(Loc.T("squad.advice.empty")), "the empty-squad hint is gone");
            Assert.IsFalse(afterText.Contains(Loc.T("squad.advice.nofront")), "the quick squad holds the front (an infantry commander and front-row troops)");

            string first = ToastView.CurrentMessage;
            Press(Loc.T("squad.quick")).onClick.Invoke();                 // a second tap changes nothing and says so
            yield return null;
            Assert.AreEqual(Game.Squad.Capacity, Game.Squad.TroopCount);
            Assert.AreNotEqual(first, ToastView.CurrentMessage);
        }
    }
}
