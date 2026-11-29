using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.UI;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// On-demand capture of real Unity frames for the V20 graphics pass (Docs/Screenshots/graphics_overhaul_v20).
    /// The Construction props are NoAI-licensed: frames are not sent to any AI service. Instead of a visual AI check, the
    /// test measures pixel statistics (non-blank frame, how much the construction site changes the same camera view)
    /// and writes them to metrics.txt for the human reviewer.
    /// </summary>
    public sealed class GraphicsV20ScreenshotTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private string outputDirectory;
        private TestClock clock;
        private bool hadQualityPref;
        private int originalQualityPref;
        private readonly System.Text.StringBuilder metrics = new System.Text.StringBuilder();

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-v20-" + Guid.NewGuid().ToString("N"));
            outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "graphics_overhaul_v20"));
            Directory.CreateDirectory(outputDirectory);
            clock = new TestClock();
            Game.ResetForTests(saveDirectory, clock);
            hadQualityPref = PlayerPrefs.HasKey(GraphicsSettingsService.PrefKey);
            originalQualityPref = PlayerPrefs.GetInt(GraphicsSettingsService.PrefKey, 0);
        }

        [TearDown]
        public void TearDown()
        {
            if (hadQualityPref) PlayerPrefs.SetInt(GraphicsSettingsService.PrefKey, originalQualityPref);
            else PlayerPrefs.DeleteKey(GraphicsSettingsService.PrefKey);
            PlayerPrefs.Save();
            GraphicsSettingsService.ResetForTests();
            GraphicsSettingsService.Load();
            GraphicsSettingsService.ApplyCurrent();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        public const int Width = 1080, Height = 1920;

        /// <summary>
        /// Renders the main game camera into a portrait RenderTexture. Batch mode has no Game view, so
        /// WaitForEndOfFrame/ScreenCapture never complete there; this works in batch and in the Editor.
        /// Screen-space overlay UI is not part of the frame (world visuals only).
        /// </summary>
        private static Texture2D RenderMainCamera(Bounds? focus = null)
        {
            Camera camera = Camera.main != null ? Camera.main : UnityEngine.Object.FindAnyObjectByType<Camera>();
            Assert.IsNotNull(camera, "no camera to render");
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            RenderTexture previousTarget = camera.targetTexture, previousActive = RenderTexture.active;
            Vector3 previousPosition = camera.transform.position;
            float previousSize = camera.orthographicSize;
            if (focus.HasValue)
            {
                // Same game-camera angle; centred on the building, zoomed to the building plus its construction-site margin.
                Bounds b = focus.Value;
                float radius = Mathf.Max(b.extents.x, b.extents.z) + 4f;
                float aspect = (float)Width / Height;
                if (camera.orthographic)
                {
                    camera.transform.position = b.center - camera.transform.forward * 80f;
                    camera.orthographicSize = radius / aspect * 1.05f; // fit the width of a portrait frame
                }
                else
                {
                    float distance = radius / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / aspect;
                    camera.transform.position = b.center - camera.transform.forward * distance;
                }
            }
            camera.targetTexture = rt;
            camera.Render();
            camera.transform.position = previousPosition;
            camera.orthographicSize = previousSize;
            RenderTexture.active = rt;
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            rt.Release();
            UnityEngine.Object.Destroy(rt);
            return texture;
        }

        private static Bounds FootprintOf(string id)
        {
            BuildingSelectable b = Find(id);
            Assert.IsNotNull(b, id);
            Bounds bounds = default; bool found = false;
            foreach (Collider c in b.GetComponentsInChildren<Collider>())
            {
                if (c.isTrigger) continue;
                if (!found) { bounds = c.bounds; found = true; } else bounds.Encapsulate(c.bounds);
            }
            Assert.IsTrue(found, id + " has no collider footprint");
            return bounds;
        }

        private IEnumerator Capture(string name, Action<Texture2D> inspect = null, Bounds? focus = null)
        {
            yield return null;
            Texture2D texture = RenderMainCamera(focus);
            File.WriteAllBytes(Path.Combine(outputDirectory, name + ".png"), texture.EncodeToPNG());
            float spread = LumaSpread(texture);
            metrics.AppendLine($"{name}.png {texture.width}x{texture.height} luma_stddev={spread:0.000}");
            Assert.Greater(spread, 0.02f, name + " is a blank frame");
            inspect?.Invoke(texture);
            UnityEngine.Object.Destroy(texture);
        }

        private static float LumaSpread(Texture2D t)
        {
            Color32[] px = t.GetPixels32();
            double sum = 0, sq = 0; int n = 0;
            for (int i = 0; i < px.Length; i += 97)
            {
                double l = (0.2126 * px[i].r + 0.7152 * px[i].g + 0.0722 * px[i].b) / 255.0;
                sum += l; sq += l * l; n++;
            }
            double mean = sum / n;
            return (float)Math.Sqrt(Math.Max(0, sq / n - mean * mean));
        }

        private static float MeanDifference(Color32[] a, Color32[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return -1f;
            double total = 0; int n = 0;
            for (int i = 0; i < a.Length; i += 31)
            {
                total += (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b)) / (3.0 * 255.0);
                n++;
            }
            return (float)(total / n);
        }

        private static BuildingSelectable Find(string id)
        {
            foreach (BuildingSelectable b in UnityEngine.Object.FindObjectsByType<BuildingSelectable>())
                if (b.BuildingId == id) return b;
            return null;
        }

        [UnityTest, Explicit("QA screenshots - run on demand")]
        public IEnumerator CaptureGraphicsV20Screens()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            GraphicsSettingsService.Set(GraphicsQuality.High, false);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capture("01_base_overview");

            Bounds steel = FootprintOf("steel_factory");
            Color32[] before = null, during = null, after = null;
            yield return Capture("02_steel_factory", t => before = t.GetPixels32(), steel);

            Assert.AreEqual(UpgradeBlockReason.None, Game.Upgrades.TryStartUpgrade("steel_factory"));
            var dressing = Find("steel_factory").GetComponent<ConstructionSiteDressing>();
            yield return new WaitForSecondsRealtime(1f);
            int propsDuring = dressing != null ? dressing.PropCount : 0;
            metrics.AppendLine($"steel_factory dressing showing={dressing != null && dressing.IsShowing} props={propsDuring}");
            yield return Capture("04_construction_active", t => during = t.GetPixels32(), steel);

            clock.Now += Game.Upgrades.RemainingSeconds(Game.Upgrades.GetJob("steel_factory")) + 1;
            Game.Tick();
            yield return new WaitForSecondsRealtime(1f);
            int propsAfter = dressing != null ? dressing.PropCount : 0;
            metrics.AppendLine($"steel_factory after completion props={propsAfter}");
            yield return Capture("05_construction_done", t => after = t.GetPixels32(), steel);

            if (Find("tank_factory") != null)
            {
                yield return Capture("03_tank_factory", null, FootprintOf("tank_factory"));
            }
            else metrics.AppendLine("03_tank_factory skipped: tank_factory is not in the starting base");

            GraphicsSettingsService.Set(GraphicsQuality.Low, false);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capture("11_low_profile", null, steel);
            GraphicsSettingsService.Set(GraphicsQuality.High, false);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capture("12_high_profile", null, steel);

            metrics.AppendLine($"diff before->active={MeanDifference(before, during):0.0000} active->done={MeanDifference(during, after):0.0000} before->done={MeanDifference(before, after):0.0000}");
            File.WriteAllText(Path.Combine(outputDirectory, "metrics.txt"), metrics.ToString());
            Debug.Log("[DEADZONE] V20 screenshots\n" + metrics);
            Assert.Greater(propsDuring, 0, "the construction site was shown during the upgrade");
            Assert.AreEqual(0, propsAfter, "the construction site was removed after completion");
        }
    }
}
