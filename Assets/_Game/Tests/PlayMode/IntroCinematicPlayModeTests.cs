using System.Collections;
using System.IO;
using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>7.txt §31: the prologue opens, shows its first panel and can be skipped immediately.</summary>
    public sealed class IntroCinematicPlayModeTests
    {
        private static string ShotFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "intro"));

        [UnityTest]
        public IEnumerator Show_ThenSkip_ClosesTheOverlay()
        {
            IntroCinematic.Show();
            yield return null;
            yield return null;
            Assert.IsTrue(IntroCinematic.IsOpen, "the cinematic overlay opens");
            Assert.AreEqual(0, IntroCinematic.CurrentScene, "the first panel is showing");
            yield return new WaitForSecondsRealtime(0.45f);
            Capture(IntroCinematic.Canvas, Path.Combine(ShotFolder, "01_intro.png"));

            IntroCinematic.Skip();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(IntroCinematic.IsOpen, "skip closes the overlay");
            Assert.AreEqual(-1, IntroCinematic.CurrentScene);
            Assert.IsTrue(File.Exists(Path.Combine(ShotFolder, "01_intro.png")), "intro screenshot written");
        }

        private static void Capture(Canvas canvas, string path)
        {
            if (canvas == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var cameraObject = new GameObject("IntroShotCamera", typeof(Camera));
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
                Object.Destroy(image);
            }
            finally
            {
                RenderTexture.active = previous;
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                camera.targetTexture = null;
                Object.Destroy(cameraObject);
                texture.Release();
            }
        }
    }
}
