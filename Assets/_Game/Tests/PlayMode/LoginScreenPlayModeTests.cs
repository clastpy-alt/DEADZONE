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
using UnityEngine.UI;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>7.txt §30–32: the real MainMenu gets the premium login layer, server choice persists, and a frame is captured.</summary>
    public sealed class LoginScreenPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-login-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator MainMenu_ShowsLoginLayer_AndServerChoicePersists()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.MainMenu);
            Assert.IsNotNull(load, "MainMenu scene must be in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            LoginScreenDecorator decorator = LoginScreenDecorator.Instance;
            Assert.IsNotNull(decorator, "the login decorator exists in the MainMenu scene");
            Assert.IsTrue(decorator.IsBuilt, "the login layer is built");
            Assert.GreaterOrEqual(decorator.ButtonCount, 5, "account, guest, server, settings, support");

            Button server = decorator.FindButton("ServerButton");
            Assert.IsNotNull(server, "server selection button");
            server.onClick.Invoke();
            yield return null;
            Assert.IsTrue(decorator.SheetOpen, "the server sheet opens");

            Button europe2 = decorator.FindButton("Server_eu-02");
            Assert.IsNotNull(europe2, "EU-2 is listed");
            Assert.IsTrue(europe2.interactable);
            europe2.onClick.Invoke();
            yield return null;
            Assert.AreEqual("eu-02", Game.Player.selectedServerId, "the chosen server is stored in the save");

            Button close = decorator.FindButton("SheetClose");
            Assert.IsNotNull(close);
            close.onClick.Invoke();
            yield return null;
            Assert.IsFalse(decorator.SheetOpen);

            Canvas canvas = FindMenuCanvas();
            Assert.IsNotNull(canvas, "the MainMenu canvas exists");
            Button intro = decorator.FindButton("IntroButton");
            Assert.IsNotNull(intro, "the cinematic button is on the login layer");
            intro.onClick.Invoke();
            yield return null;
            Assert.IsTrue(IntroCinematic.IsOpen, "the prologue opens from the login screen");
            IntroCinematic.Skip();
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.IsFalse(IntroCinematic.IsOpen, "the prologue closes on skip");

            bool hasTitle = false, hasPlay = false;
            foreach (TMPro.TMP_Text text in canvas.GetComponentsInChildren<TMPro.TMP_Text>(true))
                if (text.text == "DEADZONE") hasTitle = true;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                if (button.name == "PlayButton") hasPlay = true;
            Assert.IsTrue(hasTitle, "the original DEADZONE title stays visible on the decorated canvas");
            Assert.IsTrue(hasPlay, "the original Play button stays visible on the decorated canvas");
            SaveShot(canvas, Path.Combine(ShotFolder, "01_login.png"));
            Assert.IsTrue(File.Exists(Path.Combine(ShotFolder, "01_login.png")));
        }

        private static Canvas FindMenuCanvas()
        {
            foreach (Canvas candidate in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (candidate.name != "Canvas") continue;
                if (candidate.GetComponent<CanvasScaler>() == null) continue;
                if (candidate.GetComponent<GraphicRaycaster>() == null) continue;
                return candidate;
            }
            return null;
        }

        private static string ShotFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "login"));

        private static void SaveShot(Canvas canvas, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var cameraObject = new GameObject("LoginShotCamera", typeof(Camera));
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
