using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>7.txt §20: original Blender dressing props appear in the real Base scene, non-interactive and URP-lit.</summary>
    public sealed class BasePropDressingPlayModeTests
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
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-props-" + Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, new TestClock());
        }

        [TearDown]
        public void TearDown()
        {
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator BaseScene_GetsTheOriginalDressingProps()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            Assert.IsNotNull(load, "Base scene must be in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            BasePropDressing dressing = BasePropDressing.Instance;
            Assert.IsNotNull(dressing, "the dressing component is attached in Base");
            Assert.IsTrue(dressing.HasModel, "the Blender prop model is installed in Resources");
            Assert.GreaterOrEqual(dressing.PropCount, 8, "crate, barrel, sandbags, generator, antenna, ammo box, fuel pump and bench are placed");
            Assert.AreEqual(0, dressing.GetComponentsInChildren<Collider>(true).Length, "props never block building selection or taps");

            foreach (Renderer renderer in dressing.GetComponentsInChildren<Renderer>(true))
            {
                Assert.IsNotNull(renderer.sharedMaterial, "every prop has a material");
                StringAssert.Contains("Universal Render Pipeline", renderer.sharedMaterial.shader.name);
            }

            SaveFrame(Path.Combine(ShotFolder, "01_base_props.png"));
        }

        private static string ShotFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "base_props"));

        private static void SaveFrame(string path)
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var rt = new RenderTexture(1080, 1920, 24);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = previous;
            UnityEngine.Object.Destroy(image);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
        }
    }
}
