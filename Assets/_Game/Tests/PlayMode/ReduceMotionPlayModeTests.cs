using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.UI;
using Deadzone.World;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>02.5.6 reduce motion: the profile screen offers the option, and with it on the world map's ambient animation stands still.</summary>
    public sealed class ReduceMotionPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private int storedPref;

        [SetUp]
        public void SetUp()
        {
            storedPref = PlayerPrefs.GetInt(AccessibilitySettings.ReduceMotionPref, 0);
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-motion-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.SetInt(AccessibilitySettings.ReduceMotionPref, storedPref);
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator OpenWorld(Action<WorldMapScreen> ready)
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Player.world.exploredRadius = WorldMap.MaxRadius;   // reveal the zombie hordes
            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            for (int i = 0; i < 4; i++) yield return null;
            ready(UnityEngine.Object.FindAnyObjectByType<WorldMapScreen>());
        }

        [UnityTest]
        public IEnumerator WithMotionReduced_TheMapCrowdStandsStill_AndWithoutItMoves()
        {
            WorldMapScreen screen = null;
            yield return OpenWorld(s => screen = s);
            Assert.IsNotNull(screen);
            WorldMapView view = screen.View;

            AccessibilitySettings.ReduceMotion = true;
            yield return null;
            Vector3 still = view.CrowdOffset;
            for (int i = 0; i < 12; i++)
            {
                yield return new WaitForSecondsRealtime(0.05f);
                Assert.AreEqual(still, view.CrowdOffset, "reduced motion: the crowd does not shuffle");
            }

            AccessibilitySettings.ReduceMotion = false;
            bool moved = false;
            for (int i = 0; i < 30 && !moved; i++)
            {
                yield return new WaitForSecondsRealtime(0.05f);
                moved = view.CrowdOffset != still;
            }
            Assert.IsTrue(moved, "normal motion: the crowd shuffles");
        }

        [UnityTest]
        public IEnumerator TheProfileScreenOffersTheOption_AndTheButtonTogglesIt()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            AccessibilitySettings.ReduceMotion = false;
            MilitaryPanel.Open(MilitaryPanel.Tab.Profile);
            for (int i = 0; i < 3; i++) yield return null;

            Button FindButton() => UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<Button>(true)
                .FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>() != null && b.GetComponentInChildren<TMP_Text>().text.StartsWith(Loc.T("access.motion")));
            Button button = FindButton();
            Assert.IsNotNull(button, "the motion option is on the profile screen");
            StringAssert.Contains(Loc.T("access.motion.normal"), button.GetComponentInChildren<TMP_Text>().text);

            button.onClick.Invoke();
            Assert.IsTrue(AccessibilitySettings.ReduceMotion, "pressing it reduces motion");
            yield return null;
            StringAssert.Contains(Loc.T("access.motion.reduced"), FindButton().GetComponentInChildren<TMP_Text>().text, "the label follows the setting");
        }
    }
}
