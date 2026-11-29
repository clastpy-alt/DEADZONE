using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.Heroes;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>PHASE 03.3: equipment in the real Base scene - data, starting pieces, hero screen flow, power and persistence.</summary>
    public sealed class Phase033PlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-playmode33-" + Guid.NewGuid().ToString("N"));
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

        private static Button FindButton(Component root, string name)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == name) return button;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator BaseScene_HasTwelveEquipmentPieces_TwoPerSlot_AndTheHeroPanelHasTheEquipmentView()
        {
            yield return LoadBase();
            Assert.AreEqual(12, Game.EquipDb.definitions.Count, "run Tools > DEADZONE > Setup Phase 03.3 (Equipment) if this fails");
            Assert.AreEqual(0, Game.EquipDb.Validate().Count);
            foreach (EquipmentSlot slot in Enum.GetValues(typeof(EquipmentSlot)))
                Assert.AreEqual(2, Game.EquipDb.definitions.Count(d => d.slot == slot), slot.ToString());
            foreach (Rarity rarity in new[] { Rarity.Rare, Rarity.Epic, Rarity.Legendary, Rarity.Mythic })
                Assert.IsTrue(Game.EquipDb.definitions.Any(d => d.rarity == rarity), "rarity " + rarity);

            Assert.AreEqual(12, Game.Player.equipment.Count, "one starting piece of each type");
            Assert.IsTrue(Game.Player.equipment.All(e => !e.IsEquipped));
            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(panel);
            Assert.IsTrue(panel.HasEquipmentView, "the hero window has the 6 slots and the equipment view");
            Assert.AreEqual(6, panel.GetComponentsInChildren<EquipmentSlotView>(true).Length);
        }

        [UnityTest]
        public IEnumerator Equipping_RaisesHeroPowerAndTheTotalPlayerPower()
        {
            yield return LoadBase();
            PowerBreakdown before = PlayerPower.Calculate(Game.Player, Game.BuildingDb);
            EquipmentInstanceData weapon = Game.Player.equipment.Find(e => Game.EquipDb.Get(e.definitionId).slot == EquipmentSlot.Weapon);
            Assert.AreEqual(EquipmentResult.Success, Game.Equipment.Equip("marcus", weapon.instanceId));

            PowerBreakdown after = PlayerPower.Calculate(Game.Player, Game.BuildingDb);
            Assert.Greater(after.heroes, before.heroes);
            Assert.AreEqual(after.Total, Game.Player.combatPower, "the stored total is refreshed after equipping");

            Assert.AreEqual(EquipmentResult.EquippedElsewhere, Game.Equipment.Equip("raven", weapon.instanceId), "one piece, one hero");
            Assert.AreEqual(after.heroes, PlayerPower.Calculate(Game.Player, Game.BuildingDb).heroes, "the refused action changed nothing");

            Assert.AreEqual(EquipmentResult.Success, Game.Equipment.Unequip(weapon.instanceId));
            Assert.AreEqual(before.heroes, PlayerPower.Calculate(Game.Player, Game.BuildingDb).heroes);
        }

        [UnityTest]
        public IEnumerator HeroScreen_SlotButton_OpensTheEquipmentView_AndEquipUpgradeUnequipWork()
        {
            yield return LoadBase();
            GiveResources();
            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            FeatureRouter.Open(HudFeature.Heroes);
            yield return null;

            HeroCardTile row = panel.GetComponentsInChildren<HeroCardTile>(false).First(r => r.gameObject.activeInHierarchy); // the hero list is a card grid since the redesign
            row.Button.onClick.Invoke();
            yield return null;

            // An owned hero opens the full-screen detail; its Parts tab sends the player to the equipment view of the slot.
            Assert.IsNotNull(HeroPreviewScreen.Current, "tapping an owned hero card opens the full-screen detail");
            HeroPreviewScreen.Current.SelectTab(HeroPreviewScreen.DetailTab.Parts);
            yield return null;
            Button partsSlot = HeroPreviewScreen.Current.Content.GetComponentsInChildren<Button>(true).First(b => b.name == "Slot0");
            partsSlot.onClick.Invoke();
            yield return null;
            Assert.IsNull(HeroPreviewScreen.Current, "the detail closes while the equipment view is open");

            Button equip = FindButton(panel, "EquipButton");
            Button unequip = FindButton(panel, "UnequipButton");
            Button upgrade = FindButton(panel, "UpgradeButton");
            Assert.IsNotNull(equip);
            Assert.IsTrue(equip.interactable, "the best weapon is preselected and can be worn");
            Assert.IsFalse(unequip.interactable, "nothing worn yet");

            equip.onClick.Invoke();
            yield return null;
            EquipmentInstanceData worn = Game.Player.equipment.Find(e => e.IsEquipped);
            Assert.IsNotNull(worn, "equip button wears the selected piece");
            Assert.AreEqual(EquipmentSlot.Weapon, Game.EquipDb.Get(worn.definitionId).slot);
            Assert.IsTrue(unequip.interactable);
            Assert.IsFalse(equip.interactable, "already worn");

            long steel = Game.Wallet.Get(ResourceType.Steel);
            upgrade.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, worn.level);
            Assert.Less(Game.Wallet.Get(ResourceType.Steel), steel, "the upgrade is paid");

            unequip.onClick.Invoke();
            yield return null;
            Assert.IsFalse(worn.IsEquipped);
            Assert.AreEqual(12, Game.Player.equipment.Count, "no piece was created or lost by the UI flow");
        }

        [UnityTest]
        public IEnumerator Equipment_SurvivesSaveAndReload_WithoutRegrantingTheStartingPieces()
        {
            yield return LoadBase();
            GiveResources();
            EquipmentInstanceData armor = Game.Player.equipment.Find(e => Game.EquipDb.Get(e.definitionId).slot == EquipmentSlot.Armor);
            string id = armor.instanceId;
            Assert.AreEqual(EquipmentResult.Success, Game.Equipment.Equip("viktor", id));
            Assert.AreEqual(EquipmentResult.Success, Game.Equipment.TryUpgrade(id));
            Game.Save(true);
            long power = Game.Heroes.GetPower("viktor");

            Game.ResetForTests(saveDirectory, clock);
            yield return LoadBase();

            Assert.AreEqual(12, Game.Player.equipment.Count, "starting pieces are not granted twice");
            EquipmentInstanceData loaded = Game.Equipment.Get(id);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(2, loaded.level);
            Assert.AreEqual("viktor", loaded.equippedHeroId);
            Assert.AreEqual(power, Game.Heroes.GetPower("viktor"));
        }
    }
}
