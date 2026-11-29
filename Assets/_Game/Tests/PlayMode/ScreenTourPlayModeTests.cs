using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Combat;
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
    /// A visual aid, not a rule: opens the screens that changed most recently at 1080x1920 in Turkish and writes a PNG of each to Logs/tour, so a person can look at the
    /// real layout. It asserts only that every picture was taken. Layout rules are checked by the localization and aspect-ratio tests.
    /// </summary>
    public sealed class ScreenTourPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private Camera camera;
        private RenderTexture target;
        private Language startLanguage;
        private int pictures;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-tour-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
            startLanguage = Loc.Current;
        }

        [TearDown]
        public void TearDown()
        {
            Loc.SetLanguage(startLanguage);
            var panel = UnityEngine.Object.FindAnyObjectByType<MilitaryPanel>();
            if (panel != null) UnityEngine.Object.Destroy(panel.gameObject);
            if (camera != null) UnityEngine.Object.Destroy(camera.gameObject);
            if (target != null) target.Release();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private void Retarget()
        {
            if (camera == null)
            {
                camera = new GameObject("TourCamera").AddComponent<Camera>();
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
        }

        private IEnumerator Shot(string name)
        {
            Retarget();
            for (int i = 0; i < 6; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            yield return null;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            string folder = Path.Combine(Application.dataPath, "..", "Logs", "tour");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            UnityEngine.Object.Destroy(texture);
            pictures++;
        }

        [UnityTest]
        public IEnumerator TakePicturesOfTheRecentlyChangedScreens()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return null;
            Game.Guide.Skip();
            Game.Guide.SetTipsEnabled(false);
            Game.Troops.AddTroops("recruit_t1", 300);
            Game.Troops.AddTroops("light_tank_t1", 120);
            Game.Troops.AddTroops("artillery_t1", 60);
            Loc.SetLanguage(Language.Turkish);

            MilitaryPanel.Open(MilitaryPanel.Tab.Squad);
            yield return Shot("squad_top");
            Game.Squad.AutoAssemble();
            Game.Squad.SetPreset(FormationPreset.Assault);
            MilitaryPanel.Open(MilitaryPanel.Tab.Squad);
            yield return Shot("squad_after_quick_assault");
            MilitaryPanel.Close();

            InventoryPanel.Open();
            yield return Shot("inventory_list");
            MilitaryPanel.Open(MilitaryPanel.Tab.Map);
            yield return Shot("map");
            MilitaryPanel.Close();

            Loc.SetLanguage(Language.English);
            MilitaryPanel.Open(MilitaryPanel.Tab.Squad);
            yield return Shot("squad_en");

            Assert.AreEqual(5, pictures, "every picture was taken");
        }
    }
}
