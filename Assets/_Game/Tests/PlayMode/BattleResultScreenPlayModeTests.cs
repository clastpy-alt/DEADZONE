using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.UI;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>BattleResultScreen in the running game: scale-in from zero, rewards rolling up, close, return from the battle scene, repeat.</summary>
    public sealed class BattleResultScreenPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-battleresult-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            BattlePresentationSession.ResetForTests();
            AccessibilitySettings.ReduceMotion = false;
        }

        [TearDown]
        public void TearDown()
        {
            if (BattleResultScreen.Current != null) UnityEngine.Object.Destroy(BattleResultScreen.Current.gameObject);
            MilitaryPanel.Close();
            BattlePresentationSession.ResetForTests();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static BattleReportData Report()
        {
            var report = new BattleReportData { victory = true, title = "Stage 1", rounds = 5, heroExperience = 80 };
            report.lines.Add(new BattleReportLine { nameKey = "hero.marcus", side = CombatSide.Player, isHero = true, initial = 1, lost = 0 });
            report.lines.Add(new BattleReportLine { nameKey = "troop.recruit_t1", side = CombatSide.Player, initial = 100, lost = 12 });
            report.rewards.Add(new ResourceAmount { type = ResourceType.Food, amount = 2400 });
            return report;
        }

        private static IEnumerator WaitRealtime(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator WaitForScene(string name, float timeoutSeconds)
        {
            float end = Time.realtimeSinceStartup + timeoutSeconds;
            while (SceneManager.GetActiveScene().name != name || SceneLoader.State != SceneLoadState.Idle)
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"timed out waiting for scene {name} (state {SceneLoader.State})");
                yield return null;
            }
            yield return null;
            yield return null;
        }

        private static Button[] Buttons() => BattleResultScreen.Current.GetComponentsInChildren<Button>(true);

        [UnityTest]
        public IEnumerator Show_GrowsFromZero_RollsTheRewardsUp_AndCloseHidesIt()
        {
            BattleResultScreen.Show(Report(), null);
            Assert.IsTrue(BattleResultScreen.IsOpen);
            BattleResultScreen screen = BattleResultScreen.Current;
            var window = (RectTransform)screen.transform.Find("Window");
            Assert.AreEqual(0f, window.localScale.x, 1e-4f, "starts at zero");
            Assert.IsFalse(screen.CanRepeat, "nothing queued before: no repeat button");

            yield return null; yield return null;
            Assert.Greater(window.localScale.x, 0f);
            Assert.Less(window.localScale.x, 1f, "still growing after two frames");

            yield return WaitRealtime(BattleResultScreen.ScaleInSeconds + 0.2f);
            Assert.AreEqual(1f, window.localScale.x, 1e-3f, "full size after 0.3 s");
            Assert.IsTrue(screen.PendingRewards.All(p => p.counter.IsAnimating || p.counter.Shown == p.amount), "rewards started rolling");

            yield return WaitRealtime(AnimatedCounter.DurationSeconds + 0.2f);
            Assert.IsTrue(screen.PendingRewards.All(p => p.counter.Shown == p.amount));

            Button close = Buttons().Last();
            close.onClick.Invoke();
            yield return WaitRealtime(0.6f);
            Assert.IsFalse(BattleResultScreen.IsOpen);
            Assert.IsFalse(screen.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ReturningFromTheBattleScene_OpensTheScreen_AndRepeatPlaysTheSameStageAgain()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null; yield return null;

            Game.Wallet.Add(ResourceType.Energy, 200);
            Game.Troops.AddTroops("recruit_t1", 20);
            Assert.AreEqual(SquadResult.Success, Game.Squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("recruit_t1", 20, CombatRow.Front));
            int reportsBefore = Game.Battles.Reports.Count;

            BattlePresentationSession.QueueStageFight(1);
            SceneLoader.Load(SceneNames.Battle);
            yield return WaitForScene(SceneNames.Battle, 20f);
            yield return WaitForScene(SceneNames.Base, 30f);
            yield return WaitRealtime(0.3f);

            Assert.AreEqual(1, Game.Battles.Reports.Count - reportsBefore);
            Assert.IsTrue(BattleResultScreen.IsOpen, "the result screen opens on return");
            Assert.IsTrue(BattleResultScreen.Current.CanRepeat, "a stage fight was queued: repeat is offered");
            Assert.AreEqual(Loc.T("combat.victory"), BattleResultScreen.Current.TitleText);

            Buttons().First().onClick.Invoke(); // "Repeat" is the first of the two bottom buttons, "Close" the second
            yield return WaitForScene(SceneNames.Battle, 20f);
            yield return WaitForScene(SceneNames.Base, 30f);
            yield return WaitRealtime(0.3f);

            Assert.AreEqual(2, Game.Battles.Reports.Count - reportsBefore, "the repeat fought once more");
            Assert.IsTrue(BattleResultScreen.IsOpen);
        }

        /// <summary>Writes Docs/Screenshots/battle_result/{win,loss}.png (1080x1920). Batch mode has no Game view, so the overlay canvas is rendered by a camera into a texture.</summary>
        [UnityTest]
        public IEnumerator Screenshots_OfVictoryAndDefeat_AreWritten()
        {
            Directory.CreateDirectory(ShotFolder);
            foreach (bool victory in new[] { true, false })
            {
                BattleReportData report = Report();
                report.victory = victory;
                report.lines.Add(new BattleReportLine { nameKey = Troops.TroopCatalog.Get("light_tank_t1").nameKey, side = CombatSide.Player, initial = 60, lost = victory ? 4 : 41 });
                report.lines[0].lost = victory ? 0 : 1;
                report.injured.Add(new Troops.TroopStackData { troopId = "recruit_t1", count = 9 });
                report.rewards.Add(new ResourceAmount { type = ResourceType.Steel, amount = 860 });
                report.rewards.Add(new ResourceAmount { type = ResourceType.Gold, amount = 35 });
                if (!victory) report.rewards.Clear();
                BattleResultScreen.Show(report, () => { });
                yield return WaitRealtime(BattleResultScreen.ScaleInSeconds + AnimatedCounter.DurationSeconds + 0.4f);
                SaveShot(BattleResultScreen.Current, Path.Combine(ShotFolder, victory ? "win.png" : "loss.png"));
                Assert.IsTrue(File.Exists(Path.Combine(ShotFolder, victory ? "win.png" : "loss.png")));
            }
        }

        private static string ShotFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "battle_result"));

        private static void SaveShot(BattleResultScreen screen, string path)
        {
            var canvas = screen.GetComponent<Canvas>();
            var cameraObject = new GameObject("ShotCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            var texture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.cullingMask = ~0;
                camera.targetTexture = texture;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = texture;
                var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
                UnityEngine.Object.Destroy(image);
            }
            finally
            {
                RenderTexture.active = previous;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                camera.targetTexture = null;
                UnityEngine.Object.Destroy(cameraObject);
                texture.Release();
            }
        }

        [UnityTest]
        public IEnumerator Repeat_WithoutEnergy_ToastsAndStaysOnTheScreen()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null; yield return null;

            BattlePresentationSession.QueueStageFight(1);
            BattlePresentationSession.ClearPending();
            Assert.IsTrue(Game.Squad.IsEmpty, "a fresh game has no squad: the repeat is blocked");
            BattleResultScreen.Show(Report());
            yield return WaitRealtime(0.4f);
            Assert.IsTrue(BattleResultScreen.Current.CanRepeat);

            BattleResultScreen.RepeatLastFight();
            yield return null;
            Assert.AreEqual(SceneNames.Base, SceneManager.GetActiveScene().name, "no scene trip for a blocked fight");
            Assert.IsTrue(BattleResultScreen.IsOpen);
            Assert.AreEqual(Loc.T("combat.block." + BattleBlockReason.EmptySquad), ToastView.CurrentMessage);
        }
    }
}
