using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// HQ V1 premium screen in the real Base scene: every state is driven through the live services and checked, and a 1080x1920 picture of each of the
    /// eight required states is written to Docs/Screenshots/hq_v1 (real Unity render, Turkish).
    /// </summary>
    public sealed class HeadquartersScreenPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private const string Hq = "headquarters";
        private string saveDirectory;
        private Camera camera;
        private RenderTexture target;
        private Language startLanguage;
        private int pictures;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-hq-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            startLanguage = Loc.Current;
        }

        [TearDown]
        public void TearDown()
        {
            HeadquartersScreen.Close();
            Loc.SetLanguage(startLanguage);
            if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
            if (target != null) target.Release();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private IEnumerator Shot(string name)
        {
            if (camera == null)
            {
                camera = new GameObject("HqShotCamera").AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                target = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
            }
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
            for (int i = 0; i < 8; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "hq_v1");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            UnityEngine.Object.Destroy(texture);
            pictures++;
        }

        private static void SetLevel(string id, int level)
        {
            BuildingInstanceData instance = Game.Buildings.GetInstance(id);
            Assert.IsNotNull(instance, id + " is part of the starting base");
            instance.level = level;
            Game.Buildings.RecalculatePower();
            GameEvents.RaiseBuildingChanged(id);
        }

        private static void Fill(long amount)
        {
            foreach (ResourceType type in new[] { ResourceType.Food, ResourceType.Wood, ResourceType.Steel, ResourceType.Fuel, ResourceType.Gold, ResourceType.Diamonds })
                Game.Wallet.Add(type, amount);
        }

        private static HeadquartersScreen Screen() => HeadquartersScreen.Current;

        [UnityTest]
        public IEnumerator HeadquartersScreen_DrivesTheRealServices_InEveryState()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);
            Loc.SetLanguage(Language.Turkish);
            Fill(60_000);

            // 1. Upgrade screen at HQ 1, then a real instant upgrade (resources + diamonds in one payment).
            Assert.AreEqual(1, Game.Buildings.GetLevel(Hq));
            Assert.IsNotNull(HeadquartersScreen.Open());
            yield return null;
            StringAssert.Contains("1 → 2", Screen().LevelText.text);
            Assert.IsTrue(Screen().UpgradeButton.interactable);
            yield return Shot("01_hq_upgrade");
            long diamonds = Game.Wallet.Get(ResourceType.Diamonds);
            long price = Game.Upgrades.GetInstantUpgradeCost(Hq);
            Screen().DoInstant();
            yield return null;
            Assert.AreEqual(2, Game.Buildings.GetLevel(Hq));
            Assert.AreEqual(diamonds - price, Game.Wallet.Get(ResourceType.Diamonds));
            Assert.AreEqual(10, Game.Heroes.LevelCap, "officer cap follows the HQ at runtime");

            // 2. Level comparison at a mid level (officer stats current -> next).
            SetLevel(Hq, 12);
            Screen().Refresh();
            yield return null;
            StringAssert.Contains("12 → 13", Screen().LevelText.text);
            Assert.AreEqual(60, Game.Heroes.LevelCap);
            yield return Shot("02_level_comparison");

            // 3. Missing building requirement with a working Go button.
            SetLevel("research_lab", 1);
            SetLevel("steel_factory", 1);
            Screen().Refresh();
            yield return null;
            Assert.Greater(Screen().GoButtons.Count, 0, "unmet requirements offer Go");
            Assert.IsFalse(Screen().UpgradeButton.interactable);
            yield return Shot("03_requirement_missing");

            // 4. Requirements completed (and enough resources): the upgrade becomes possible.
            foreach (BuildingRequirement requirement in Game.Upgrades.CheckUpgrade(Hq).unmetRequirements) SetLevel(requirement.buildingId, requirement.level);
            Screen().Refresh();
            yield return null;
            Assert.AreEqual(0, Screen().GoButtons.Count);
            Assert.IsTrue(Screen().UpgradeButton.interactable, Game.Upgrades.CheckUpgrade(Hq).reason.ToString());
            yield return Shot("04_requirements_met");

            // 5. Not enough resources: red amount, upgrade disabled, nothing is charged when pressed.
            long food = Game.Wallet.Get(ResourceType.Food);
            Assert.IsTrue(Game.Wallet.TrySpend(ResourceType.Food, food));
            Screen().Refresh();
            yield return null;
            Assert.AreEqual(UpgradeBlockReason.InsufficientResources, Game.Upgrades.CheckUpgrade(Hq).reason);
            Assert.IsFalse(Screen().UpgradeButton.interactable);
            Screen().OnUpgrade();
            Assert.AreEqual(12, Game.Buildings.GetLevel(Hq));
            Assert.IsNull(Game.Upgrades.GetJob(Hq));
            yield return Shot("05_resources_short");

            // 6. Info table: the 30 live rows.
            Screen().ShowTable();
            yield return null;
            Assert.IsTrue(Screen().TableOpen);
            Assert.AreEqual(30, Screen().TableRows.Count);
            Assert.AreEqual("30", Screen().TableRows[29].text);
            yield return Shot("06_info_table");
            Screen().CloseOverlay();

            // 7. Active construction with the 5-minute diamond speed-up, then finishing it.
            Fill(60_000);
            Screen().OnUpgrade();
            yield return null;
            ConstructionJobData job = Game.Upgrades.GetJob(Hq);
            Assert.IsNotNull(job, Screen().LastMessage);
            Assert.AreEqual(HeadquartersProgression.Row(13).durationSeconds, job.endUtc - job.startUtc);
            Assert.IsFalse(Screen().UpgradeButton.interactable);
            yield return Shot("07_active_construction");
            long speedUp = Game.Upgrades.GetInstantFinishCost(Hq);
            Assert.AreEqual(HeadquartersProgressionConfig.InstantDiamonds(Game.Upgrades.RemainingSeconds(job)), speedUp);
            Screen().OnSpeedUp();
            yield return null;
            Assert.AreEqual(13, Game.Buildings.GetLevel(Hq));

            // 8. Maximum level.
            SetLevel(Hq, 30);
            Screen().Refresh();
            yield return null;
            Assert.IsNull(Screen().UpgradeButton);
            Assert.AreEqual(UpgradeBlockReason.MaxLevel, Game.Upgrades.CheckUpgrade(Hq).reason);
            Assert.AreEqual(150, Game.Heroes.LevelCap);
            yield return Shot("08_max_level");

            Assert.AreEqual(8, pictures);
        }

        [UnityTest]
        public IEnumerator GoButton_SelectsTheRequiredBuilding()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            SetLevel(Hq, 12);
            SetLevel("research_lab", 1);
            HeadquartersScreen.Open();
            yield return null;
            Assert.Greater(Screen().GoButtons.Count, 0);
            string wanted = Game.Upgrades.CheckUpgrade(Hq).unmetRequirements[0].buildingId;
            Screen().GoButtons[0].onClick.Invoke();
            for (int i = 0; i < 3; i++) yield return null;
            Assert.IsNull(HeadquartersScreen.Current, "the screen closes");
            Assert.IsNotNull(BuildingSelectionController.Current);
            Assert.AreEqual(wanted, BuildingSelectionController.Current.BuildingId);
        }

        [UnityTest]
        public IEnumerator BuildingSheet_OpensTheHeadquartersScreen()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            BuildingSelectable hq = null;
            foreach (BuildingSelectable b in UnityEngine.Object.FindObjectsByType<BuildingSelectable>())
                if (b.BuildingId == Hq) hq = b;
            Assert.IsNotNull(hq);
            GameEvents.RaiseBuildingSelected(hq);
            yield return null;
            var sheet = UnityEngine.Object.FindAnyObjectByType<BuildingInfoPanel>();
            Assert.IsNotNull(sheet);
            var field = typeof(BuildingInfoPanel).GetField("upgradeButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var upgrade = (UnityEngine.UI.Button)field.GetValue(sheet);
            Assert.IsNotNull(upgrade);
            Assert.IsTrue(upgrade.interactable);
            upgrade.onClick.Invoke();
            Assert.IsNotNull(HeadquartersScreen.Current, "the HQ upgrade button opens the premium screen");
        }
    }
}
