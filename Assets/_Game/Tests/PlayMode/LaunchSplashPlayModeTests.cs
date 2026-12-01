using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>7.txt §30: the launch splash appears over Bootstrap, the menu still loads, and the splash fades away.</summary>
    public sealed class LaunchSplashPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-splash-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator Bootstrap_ShowsSplash_ThenLoadsTheMenuAndFades()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Bootstrap);
            Assert.IsNotNull(load, "Bootstrap scene must be in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;

            LaunchSplash splash = LaunchSplash.Instance;
            Assert.IsNotNull(splash, "the splash is created in the Bootstrap scene");
            Assert.IsTrue(splash.IsVisible, "the splash is visible");

            yield return new WaitForSecondsRealtime(0.6f);
            Capture(splash.Canvas, Path.Combine(ShotFolder, "01_splash.png"));

            float deadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().name != SceneNames.MainMenu && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name, "Bootstrap still loads the menu");

            yield return new WaitForSecondsRealtime(2f);
            Assert.IsTrue(LaunchSplash.Instance == null || !LaunchSplash.Instance.IsVisible, "the splash fades out");
            Assert.IsTrue(File.Exists(Path.Combine(ShotFolder, "01_splash.png")), "splash screenshot written");
        }

        private static string ShotFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "splash"));

        private static void Capture(Canvas canvas, string path)
        {
            if (canvas == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var cameraObject = new GameObject("SplashShotCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            var texture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            RenderMode previousMode = canvas.renderMode;
            Camera previousCamera = canvas.worldCamera;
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
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                camera.targetTexture = null;
                UnityEngine.Object.Destroy(cameraObject);
                texture.Release();
            }
        }
    }
}
