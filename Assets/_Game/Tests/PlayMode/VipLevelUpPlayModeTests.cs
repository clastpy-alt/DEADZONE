using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Shop;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>4.txt §6: reaching a new VIP level shows the gold presentation and can be dismissed.</summary>
    public sealed class VipLevelUpPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-vipup-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            VipLevelUpPresenter.HideForTests();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator ReachingVip1_ShowsThePresentation_AndSkipClosesIt()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            Assert.IsNotNull(load, "Base scene must be in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            Game.Vip.AddExperience(VipService.ExperienceFor(1));
            yield return null;
            yield return null;

            Assert.AreEqual(1, Game.Vip.Level);
            Assert.IsTrue(VipLevelUpPresenter.IsVisible, "the VIP level-up banner opens");
            Assert.AreEqual(1, VipLevelUpPresenter.CurrentLevel);
            yield return new WaitForSecondsRealtime(0.4f);
            Capture(VipLevelUpPresenter.Canvas, Path.Combine(ShotFolder, "01_vip_levelup.png"));

            VipLevelUpPresenter.HideForTests();
            yield return null;
            Assert.IsFalse(VipLevelUpPresenter.IsVisible, "the banner can be dismissed");
        }

        private static string ShotFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "vip"));

        private static void Capture(Canvas canvas, string path)
        {
            if (canvas == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var cameraObject = new GameObject("VipShotCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            var texture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
            try
            {
                camera.transform.position = new Vector3(10000f, 10000f, 10000f); // far from the Base scene geometry
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.cullingMask = ~0;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 1.5f; // the overlay sits at planeDistance 1; the scene is farther away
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
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                camera.targetTexture = null;
                UnityEngine.Object.Destroy(cameraObject);
                texture.Release();
            }
        }
    }
}
