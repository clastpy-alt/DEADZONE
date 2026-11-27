using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Combat;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.SaveSystem;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>04.4.6 in the real panel: a lost fight shows its reason, the replay jumps to the round the front fell, and the squad screen opens.</summary>
    public sealed class BattleAdvicePlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-advice-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            MilitaryPanel.Close();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static Button FindButton(string text) =>
            UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<Button>().FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>() != null && b.GetComponentInChildren<TMP_Text>().text == text);

        [UnityTest]
        public IEnumerator ALostFightShowsItsReason_ReplayJumpsToTheRound_AndTheSquadScreenOpens()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;

            Game.Wallet.Add(ResourceType.Energy, 1000);
            Game.Troops.AddTroops("recruit_t1", 3);
            Game.Troops.AddTroops("artillery_t1", 40);
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("recruit_t1", 3, CombatRow.Front));
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("artillery_t1", Math.Min(40, Game.Squad.Capacity - 3), CombatRow.Back));
            var zombies = StageCatalog.BuildZombies(new[] { new KeyValuePair<ZombieKind, long>(ZombieKind.Walker, 120), new KeyValuePair<ZombieKind, long>(ZombieKind.Runner, 60) }, 6);
            Assert.AreEqual(BattleBlockReason.None, Game.Battles.FightCustom("advice", 0, 1, zombies, new List<ResourceAmount>(), out BattleReportData report));
            Assert.IsFalse(report.victory);
            Assert.GreaterOrEqual(report.frontFellRound, 0);

            MilitaryPanel.Open(MilitaryPanel.Tab.Battle);
            yield return null;
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            string all = string.Join("\n", panel.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
            StringAssert.Contains(Loc.T("advice.title"), all);
            StringAssert.Contains(string.Format(Loc.T("advice.frontcollapse"), report.frontFellRound), all);

            Button replay = FindButton(string.Format(Loc.T("advice.replay"), report.frontFellRound));
            Assert.IsNotNull(replay, "the replay jump button");
            replay.onClick.Invoke();
            yield return null;
            all = string.Join("\n", panel.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
            StringAssert.Contains(string.Format(Loc.T("battle.round"), report.frontFellRound, report.timeline.Count - 1), all, "the replay starts at the round the front fell");

            Button squad = FindButton(Loc.T("advice.squad"));
            Assert.IsNotNull(squad);
            squad.onClick.Invoke();
            yield return null;
            all = string.Join("\n", panel.GetComponentsInChildren<TMP_Text>().Select(t => t.text));
            StringAssert.Contains(Loc.T("combat.squad"), all);
        }
    }
}
