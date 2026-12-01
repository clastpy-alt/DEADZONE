using System.Collections;
using System.IO;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>DZ-023: licensed walkers animate on the battle presentation line and render without errors.</summary>
    public sealed class BattlePresentationPlayModeTests
    {
        private GameObject stage;
        private WorldMapZombieCrowd crowd;
        private int errorLogs;

        private void CountErrors(string m, string s, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) errorLogs++;
        }

        [SetUp] public void SetUp() => Application.logMessageReceived += CountErrors;

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CountErrors;
            crowd?.Dispose();
            crowd = null;
            if (stage != null) Object.Destroy(stage);
        }

        private static GameObject LoadWalker()
        {
#if UNITY_EDITOR
            var set = UnityEditor.AssetDatabase.LoadAssetAtPath<WorldMapZombieSet>("Assets/_Game/Art/Fab/Premium/Resources/WorldMapZombies.asset");
            if (set == null || set.walker == null)
                Assert.Ignore("Licensed zombie walker not installed (git-ignored Fab).");
            WorldMapZombieSet.OverrideForTests(set);
            return set.walker;
#else
            Assert.Ignore("Editor-only Fab assets.");
            return null;
#endif
        }

        [UnityTest]
        public IEnumerator BattleLine_WalkersAnimate_AndCaptureFrame()
        {
            LoadWalker();
            stage = BattlePresentationStage.Build(5, out Camera camera, out crowd);
            if (!crowd.IsUsable) Assert.Ignore("No walker prefab.");

            Assert.Greater(crowd.ActiveCount, 0);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                crowd.Tick(t, false, null);
                yield return null;
            }

            var rt = new RenderTexture(1080, 1920, 24);
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var frame = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            frame.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;

            // A blank frame (camera pointed at nothing) used to pass; require the ground and walkers to be visible.
            Color background = camera.backgroundColor;
            Color32[] pixels = frame.GetPixels32();
            int differing = 0, walkerPixels = 0, magentaPixels = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                float d = Mathf.Abs(c.r - background.r) + Mathf.Abs(c.g - background.g) + Mathf.Abs(c.b - background.b);
                if (d > 0.06f) differing++;
                if (i / 1080 > 1920 / 3 && i / 1080 < 1920 * 3 / 4 && d > 0.25f) walkerPixels++;
                // Missing/unsupported shaders render as pure magenta; the battle VFX must never do that.
                if (c.r > 0.8f && c.b > 0.8f && c.g < 0.25f) magentaPixels++;
            }
            Assert.Greater(differing, pixels.Length / 10, "stage ground visible in the frame");
            Assert.Greater(walkerPixels, 2000, "walkers visible in the middle band of the frame");
            Assert.AreEqual(0, magentaPixels, "no magenta (missing-shader) particles in the battle frame");

            string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "graphics_overhaul_v20");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "13_battle_zombie_line.png"), frame.EncodeToPNG());

            Object.Destroy(frame);
            rt.Release();
            Object.Destroy(rt);
            WorldMapZombieSet.ClearOverrideForTests();
            Assert.AreEqual(0, errorLogs);
        }
    }
}