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
    /// <summary>04.2.2 in the real squad screen: save a layout with the button, change the squad, load it back with the button.</summary>
    public sealed class SquadTemplatePlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-squadtpl-" + Guid.NewGuid().ToString("N"));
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

        private static Button[] Buttons(string label) =>
            UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>().GetComponentsInChildren<Button>(true)
                .Where(b => b.GetComponentInChildren<TMP_Text>() != null && b.GetComponentInChildren<TMP_Text>().text == label).ToArray();

        [UnityTest]
        public IEnumerator SaveWithTheButton_ChangeTheSquad_LoadWithTheButton()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;

            Game.Troops.AddTroops("recruit_t1", 30);
            Assert.AreEqual(SquadResult.Success, Game.Squad.SetTroops("recruit_t1", 12, CombatRow.Front));
            Game.Squad.SetPreset(FormationPreset.Assault);
            MilitaryPanel.Open(MilitaryPanel.Tab.Squad);
            for (int i = 0; i < 3; i++) yield return null;

            Button[] saves = Buttons(Loc.T("squad.template.save"));
            Button[] loads = Buttons(Loc.T("squad.template.load"));
            Assert.AreEqual(SquadService.TemplateSlots, saves.Length, "three template rows with a save button");
            Assert.AreEqual(SquadService.TemplateSlots, loads.Length);

            saves[0].onClick.Invoke();
            Assert.IsNotNull(Game.Squad.GetTemplate(0), "the button saved the layout");
            yield return null;

            Game.Squad.SetTroops("recruit_t1", 3, CombatRow.Back);
            Game.Squad.SetPreset(FormationPreset.Fortress);
            yield return null;

            Buttons(Loc.T("squad.template.load"))[0].onClick.Invoke();
            SquadSlotData slot = Game.Squad.Squad.slots.Single();
            Assert.AreEqual(12, slot.count);
            Assert.AreEqual(CombatRow.Front, slot.row);
            Assert.AreEqual(FormationPreset.Assault, Game.Squad.Squad.preset);
            Assert.AreEqual(30, Game.Troops.GetCount("recruit_t1"), "no troops were spent");

            Buttons(Loc.T("squad.template.load"))[1].onClick.Invoke();     // empty slot: refused, squad unchanged
            Assert.AreEqual(12, Game.Squad.Squad.slots.Single().count);
            Assert.IsNotNull(ToastView.CurrentMessage);
        }
    }
}
