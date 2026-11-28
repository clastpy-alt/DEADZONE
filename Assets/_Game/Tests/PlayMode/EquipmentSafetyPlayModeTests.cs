using System;
using System.Collections;
using System.IO;
using System.Linq;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Data;
using Deadzone.Equipment;
using Deadzone.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>03.3.3 in the real hero window: lock a piece, see why it cannot go, unlock it, tap Dismantle twice (preview first) and get the refund.</summary>
    public sealed class EquipmentSafetyPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-equipsafe-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static Button Find(Component root, string name) => root.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name);

        [UnityTest]
        public IEnumerator LockBlocksDismantle_ThenTwoTapsDismantleAndPayTheRefund()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            FeatureRouter.Open(HudFeature.Heroes);
            yield return null;
            panel.GetComponentsInChildren<HeroRowView>(false).First(r => r.gameObject.activeInHierarchy).Button.onClick.Invoke();
            yield return null;
            panel.GetComponentsInChildren<EquipmentSlotView>(true).First(s => s.name == "Slot0").Button.onClick.Invoke();
            yield return null;

            Button lockButton = Find(panel, "LockButton"), dismantle = Find(panel, "DismantleButton");
            Assert.IsNotNull(lockButton, "the lock button is built next to the equipment actions");
            Assert.IsNotNull(dismantle);
            Assert.IsTrue(dismantle.interactable, "a spare piece in the bag can be dismantled");
            int pieces = Game.Player.equipment.Count;

            // Lock: the piece is protected and the button says so.
            lockButton.onClick.Invoke();
            yield return null;
            EquipmentInstanceData target = Game.Player.equipment.First(e => e.locked);
            Assert.IsFalse(dismantle.interactable, "a locked piece cannot be dismantled");
            Assert.AreEqual(EquipmentResult.Locked, Game.Equipment.Dismantle(target.instanceId));
            Assert.AreEqual(pieces, Game.Player.equipment.Count);

            // Unlock, then the first tap only shows the refund and arms the button.
            lockButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(target.locked);
            Assert.IsTrue(dismantle.interactable);
            long steel = Game.Wallet.Get(ResourceType.Steel), gold = Game.Wallet.Get(ResourceType.Gold);
            var refund = Game.Equipment.DismantleRefund(target);

            dismantle.onClick.Invoke();
            yield return null;
            Assert.AreEqual(pieces, Game.Player.equipment.Count, "the first tap dismantles nothing");
            Assert.AreEqual(steel, Game.Wallet.Get(ResourceType.Steel));
            Assert.AreEqual(Loc.T("equip.dismantle.confirm"), dismantle.GetComponentInChildren<TMP_Text>().text);

            // The second tap on the same piece does it and pays the previewed refund.
            dismantle.onClick.Invoke();
            yield return null;
            Assert.AreEqual(pieces - 1, Game.Player.equipment.Count);
            Assert.IsNull(Game.Equipment.Get(target.instanceId));
            Assert.AreEqual(steel + refund.Where(r => r.type == ResourceType.Steel).Sum(r => r.amount), Game.Wallet.Get(ResourceType.Steel));
            Assert.AreEqual(gold + refund.Where(r => r.type == ResourceType.Gold).Sum(r => r.amount), Game.Wallet.Get(ResourceType.Gold));
            Assert.IsNotNull(ToastView.CurrentMessage);

            // Bulk: keep one spare piece locked; the two taps remove every other spare piece (R and SR), never the locked or the rarer ones.
            EquipmentInstanceData keep = Game.Equipment.Spare(Rarity.Epic).First();
            Game.Equipment.SetLocked(keep.instanceId, true);
            yield return null;
            Button bulk = Find(panel, "BulkDismantleButton");
            Assert.IsNotNull(bulk);
            int spare = Game.Equipment.Spare(Rarity.Epic).Count;
            int rarer = Game.Player.equipment.Count(e => Game.Equipment.GetDefinition(e).rarity > Rarity.Epic);
            Assert.Greater(spare, 0);
            int total = Game.Player.equipment.Count;

            bulk.onClick.Invoke();
            yield return null;
            Assert.AreEqual(total, Game.Player.equipment.Count, "the first bulk tap only previews");

            bulk.onClick.Invoke();
            yield return null;
            Assert.AreEqual(total - spare, Game.Player.equipment.Count);
            Assert.IsNotNull(Game.Equipment.Get(keep.instanceId), "the locked piece survives the bulk action");
            Assert.AreEqual(rarer, Game.Player.equipment.Count(e => Game.Equipment.GetDefinition(e).rarity > Rarity.Epic), "pieces above SR are untouched");
            Assert.AreEqual(0, Game.Equipment.Spare(Rarity.Epic).Count, "nothing spare is left");
            Assert.IsFalse(bulk.interactable);
        }
    }
}
