using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// Smoke test by pressing everything: every enabled button of every military tab, the heroes, inventory and construction windows is pressed once in a game that
    /// has resources, troops and a squad. A press must not throw or log an error (PlayMode fails a test on those). It checks nothing about what the buttons do,
    /// only that none of them breaks the game, which is where a hidden null reference after a UI change shows up first.
    /// </summary>
    public sealed class UiClickSmokePlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private int clicks;
        private readonly StringBuilder log = new StringBuilder();

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-smoke-" + Guid.NewGuid().ToString("N"));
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

        private static string Label(Button button)
        {
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            return text != null ? text.text : string.Empty;
        }

        private static string Signature(Button button)
        {
            var sb = new StringBuilder(button.name);
            for (Transform p = button.transform.parent; p != null && sb.Length < 120; p = p.parent) sb.Insert(0, p.name + "/");
            return sb + "|" + Label(button);
        }

        private static bool IsClose(Button button)
        {
            string label = Label(button);
            return button.name.IndexOf("Close", StringComparison.OrdinalIgnoreCase) >= 0 || button.name.IndexOf("Dim", StringComparison.OrdinalIgnoreCase) >= 0
                || label == Loc.T("popup.close") || label == "X";
        }

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private IEnumerator PressAll(string screen, Action open, Func<Component> root, int cap)
        {
            var visited = new HashSet<string>();
            int pressed = 0;
            for (int round = 0; round < cap; round++)
            {
                open();
                yield return Frames(2);
                Component rootComponent = root();
                if (rootComponent == null) break;
                Button next = rootComponent.GetComponentsInChildren<Button>(false)
                    .FirstOrDefault(b => b != null && b.interactable && b.gameObject.activeInHierarchy && !IsClose(b) && visited.Add(Signature(b)));
                if (next == null) break;
                next.onClick.Invoke();
                pressed++;
                clicks++;
                yield return Frames(2);
            }
            log.AppendLine($"{screen}: {pressed} button(s) pressed");
        }

        [UnityTest]
        public IEnumerator EveryEnabledButton_CanBePressed_WithoutBreakingTheGame()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType))) Game.Wallet.Add(type, 200000);
            Game.Troops.AddTroops("recruit_t1", 400);
            Game.Troops.AddTroops("light_tank_t1", 150);
            Game.Troops.AddTroops("artillery_t1", 80);
            Game.Squad.AutoAssemble();

            foreach (MilitaryPanel.Tab tab in Enum.GetValues(typeof(MilitaryPanel.Tab)))
            {
                MilitaryPanel.Tab captured = tab;
                yield return PressAll("Military." + tab, () => MilitaryPanel.Open(captured), () => UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>(), 70);
            }
            MilitaryPanel.Close();

            yield return PressAll("Heroes", HeroesPanel.Open, () => UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include), 50);
            yield return PressAll("Inventory", InventoryPanel.Open, () => UnityEngine.Object.FindAnyObjectByType<InventoryPanel>(FindObjectsInactive.Include), 50);
            yield return PressAll("ConstructionQueue", ConstructionQueuePanel.Open, () => UnityEngine.Object.FindAnyObjectByType<ConstructionQueuePanel>(FindObjectsInactive.Include), 20);

            string report = log.ToString();
            Debug.Log("UI click smoke test: " + clicks + " presses\n" + report);
            string folder = Path.Combine(Application.dataPath, "..", "Logs");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "ui_click_smoke.txt"), clicks + " presses\n" + report);
            Assert.Greater(clicks, 100, "the test must really press the screens' buttons (it pressed " + clicks + ")\n" + report);
        }
    }
}
