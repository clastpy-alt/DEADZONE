using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Troops;
using Deadzone.UI;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// DZ-023 real flow: Base → Battle.unity (presentation) → CombatEngine result through BattleService → back to Base,
    /// energy paid and rewards/reports given exactly once, battle tab reopened with the report.
    /// </summary>
    public sealed class BattleFlowPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-battleflow-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            BattlePresentationSession.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            MilitaryPanel.Close();
            BattlePresentationSession.ResetForTests();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator LoadBase()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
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

        private static void PrepareSquad()
        {
            Game.Wallet.Add(ResourceType.Energy, 100);
            Game.Troops.AddTroops("recruit_t1", 20);
            Assert.AreEqual(SquadResult.Success, Game.Squad.AddHero("marcus"));
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("recruit_t1", 20, CombatRow.Front));
        }

        [UnityTest]
        public IEnumerator StageFight_GoesThroughBattleScene_PaysOnce_AndReturnsToBaseWithReport()
        {
            yield return LoadBase();
            PrepareSquad();
            long energyBefore = Game.Wallet.Get(ResourceType.Energy);
            int reportsBefore = Game.Battles.Reports.Count;

            BattlePresentationSession.QueueStageFight(1);
            SceneLoader.Load(SceneNames.Battle);
            yield return WaitForScene(SceneNames.Battle, 20f);
            Assert.AreEqual(0, Game.Battles.Reports.Count - reportsBefore, "the fight is not resolved before the presentation");

            yield return WaitForScene(SceneNames.Base, 30f);
            Assert.AreEqual(1, Game.Battles.Reports.Count - reportsBefore, "exactly one report");
            Assert.AreEqual(StageCatalog.EnergyPerBattle, energyBefore - Game.Wallet.Get(ResourceType.Energy), "energy charged once");
            Assert.AreEqual(1, Game.Battles.Progress.clearedStage, "stage 1 cleared by the starting squad");
            Assert.AreEqual(0, BattlePresentationSession.PendingStage, "pending intent consumed");

            Assert.IsTrue(MilitaryPanel.IsOpen, "battle tab reopens on return");
            Assert.IsFalse(BattlePresentationSession.HasResult, "the panel consumed the result");

            // Nothing fires a second time while the player stays on Base.
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(1, Game.Battles.Reports.Count - reportsBefore);
            Assert.AreEqual(StageCatalog.EnergyPerBattle, energyBefore - Game.Wallet.Get(ResourceType.Energy));
        }

        [UnityTest]
        public IEnumerator EnteringBattleWithoutIntent_ChangesNothing_AndReturnsToBase()
        {
            yield return LoadBase();
            PrepareSquad();
            long energyBefore = Game.Wallet.Get(ResourceType.Energy);
            int reportsBefore = Game.Battles.Reports.Count;

            SceneLoader.Load(SceneNames.Battle);
            yield return WaitForScene(SceneNames.Battle, 20f);
            yield return WaitForScene(SceneNames.Base, 30f);

            Assert.AreEqual(reportsBefore, Game.Battles.Reports.Count);
            Assert.AreEqual(energyBefore, Game.Wallet.Get(ResourceType.Energy));
            Assert.IsFalse(BattlePresentationSession.HasResult);
        }
    }
}
