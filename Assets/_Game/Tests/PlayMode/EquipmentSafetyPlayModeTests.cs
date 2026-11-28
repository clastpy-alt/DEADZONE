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
            if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
            if (target != null) target.Release();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static Button Find(Component root, string name) => root.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == name);

        private static void AssertNoOverlap(params Button[] buttons)
        {
            buttons = buttons.Where(b => b != null).ToArray();
            var rects = new Rect[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                var corners = new Vector3[4];
                ((RectTransform)buttons[i].transform).GetWorldCorners(corners);
                rects[i] = Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
            }
            for (int i = 0; i < rects.Length; i++)
                for (int j = i + 1; j < rects.Length; j++)
                    Assert.IsFalse(rects[i].Overlaps(rects[j]), buttons[i].name + " overlaps " + buttons[j].name);
        }

        private Camera camera;
        private RenderTexture target;

        /// <summary>Puts every overlay canvas on a 1080x1920 render texture, so the layout is the portrait one whatever the Game view size is.</summary>
        private void RetargetToPortraitTexture()
        {
            if (camera == null)
            {
                camera = new GameObject("EquipSafetyCamera").AddComponent<Camera>();
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                target = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
            }
            foreach (Canvas canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
        }

        private void SavePicture(string name)
        {
            try
            {
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;
                string folder = Path.Combine(Application.dataPath, "..", "Reports", "quick");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
                UnityEngine.Object.Destroy(texture);
            }
            catch (Exception) { /* a picture is a bonus; the assertions above are the test */ }
        }

        /// <summary>The new row sits at fixed offsets from the top of the equipment view; prove it is on screen, not below the bottom edge.</summary>
        private static void AssertInsideWindow(Button button)
        {
            Assert.IsNotNull(button);
            var canvasRect = (RectTransform)button.transform.parent;   // the equipment view fills the hero window
            var canvas = new Vector3[4];
            var corners = new Vector3[4];
            canvasRect.GetWorldCorners(canvas);
            ((RectTransform)button.transform).GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                Assert.GreaterOrEqual(corner.x, canvas[0].x - 0.5f, button.name + " left");
                Assert.LessOrEqual(corner.x, canvas[2].x + 0.5f, button.name + " right");
                Assert.GreaterOrEqual(corner.y, canvas[0].y - 0.5f, button.name + " bottom edge is below the hero window");
                Assert.LessOrEqual(corner.y, canvas[2].y + 0.5f, button.name + " top");
            }
        }

        [UnityTest]
        public IEnumerator LockBlocksDismantle_ThenTwoTapsDismantleAndPayTheRefund()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            Game.Guide.Skip();                                  // the first-time guide and its tips would cover the lower half of the window
            Game.Guide.SetTipsEnabled(false);
            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            FeatureRouter.Open(HudFeature.Heroes);
            yield return null;
            panel.GetComponentsInChildren<HeroRowView>(false).First(r => r.gameObject.activeInHierarchy).Button.onClick.Invoke();
            yield return null;
            panel.GetComponentsInChildren<EquipmentSlotView>(true).First(s => s.name == "Slot0").Button.onClick.Invoke();
            yield return null;

            RetargetToPortraitTexture();
            for (int i = 0; i < 4; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            Button lockButton = Find(panel, "LockButton"), dismantle = Find(panel, "DismantleButton");
            Assert.IsNotNull(lockButton, "the lock button is built next to the equipment actions");
            Assert.IsNotNull(dismantle);
            Assert.IsTrue(dismantle.interactable, "a spare piece in the bag can be dismantled");
            AssertInsideWindow(lockButton);
            AssertInsideWindow(dismantle);
            AssertInsideWindow(Find(panel, "BulkDismantleButton"));
            AssertNoOverlap(lockButton, dismantle, Find(panel, "BulkDismantleButton"), Find(panel, "UpgradeButton"), Find(panel, "UnequipButton"), Find(panel, "EquipButton"),
                panel.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name == "CloseButton"));
            SavePicture("equipment_safety_view");

            // 03.3.2: the selected weapon (the SR sniper rifle) belongs to the Recon set; the comparison shows the set, how many pieces would be worn and the steps.
            string viewText = string.Join("\n", panel.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text));
            Assert.IsTrue(viewText.Contains(Loc.T("equip.set.recon")), "the selected piece's set is named");
            Assert.IsTrue(viewText.Contains("(1/5)"), "one of five pieces of the set would be worn");
            Assert.IsTrue(viewText.Contains(string.Format(Loc.T("equip.set.tier"), 2, string.Empty).TrimEnd()), "the 2-piece step is listed");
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

        [UnityTest]
        public IEnumerator TheSafetyButtons_StillWork_AfterThePanelWasDisabledAndEnabledAgain()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);

            var panel = UnityEngine.Object.FindAnyObjectByType<HeroesPanel>(FindObjectsInactive.Include);
            FeatureRouter.Open(HudFeature.Heroes);
            yield return null;
            panel.enabled = false;                                  // OnDisable removes the listeners ...
            yield return null;
            panel.enabled = true;                                   // ... OnEnable must wire them again
            yield return null;

            panel.GetComponentsInChildren<HeroRowView>(false).First(r => r.gameObject.activeInHierarchy).Button.onClick.Invoke();
            yield return null;
            panel.GetComponentsInChildren<EquipmentSlotView>(true).First(s => s.name == "Slot0").Button.onClick.Invoke();
            yield return null;

            Assert.AreEqual(1, panel.GetComponentsInChildren<Button>(true).Count(b => b.name == "LockButton"), "re-enabling does not build a second row");
            Assert.AreEqual(0, Game.Player.equipment.Count(e => e.locked));
            Find(panel, "LockButton").onClick.Invoke();
            yield return null;
            Assert.AreEqual(1, Game.Player.equipment.Count(e => e.locked), "the lock button still works after the panel was re-enabled, and fires once");
        }
    }
}
