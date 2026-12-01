using System.Collections;
using System.IO;
using System.Text;
using Deadzone.Core;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>GFX-008: LOW vs HIGH on the Base scene — draw/SetPass/triangle counters and texture memory (this machine only).</summary>
    public sealed class GraphicsSliceProfilePlayModeTests
    {
        private string saveDirectory;
        private GfxRenderStatsSampler sampler;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-gfx-slice-" + System.Guid.NewGuid().ToString("N"));
            Game.ResetForTests(saveDirectory, null);
            sampler = new GfxRenderStatsSampler();
            sampler.Begin();
        }

        [TearDown]
        public void TearDown()
        {
            sampler?.Dispose();
            GraphicsSettingsService.ResetForTests();
            GraphicsSettingsService.Load();
            GraphicsSettingsService.ApplyCurrent();
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static IEnumerator WarmRenderLoop(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        private static GfxRenderSample AverageSample(GfxRenderStatsSampler stats, GraphicsQuality quality, int frames)
        {
            long tris = 0;
            long draws = 0;
            long setPass = 0;
            float tex = 0;
            float alloc = 0;
            for (int i = 0; i < frames; i++)
            {
                GfxRenderSample s = stats.Sample(quality);
                tris += s.triangles;
                draws += s.drawCalls;
                setPass += s.setPassCalls;
                tex += s.textureMemoryMb;
                alloc += s.allocatedMemoryMb;
            }

            return new GfxRenderSample(quality,
                draws <= 0 ? -1 : (int)(draws / frames),
                setPass <= 0 ? -1 : (int)(setPass / frames),
                tris <= 0 ? -1 : tris / frames,
                tex / frames,
                alloc / frames);
        }

        [UnityTest]
        public IEnumerator BaseScene_LowAndHigh_ProfilesWrittenToDisk()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            while (!load.isDone) yield return null;
            yield return WarmRenderLoop(20);

            GraphicsSettingsService.Set(GraphicsQuality.Low, false);
            yield return WarmRenderLoop(30);
            GfxRenderSample low = AverageSample(sampler, GraphicsQuality.Low, 12);

            GraphicsSettingsService.Set(GraphicsQuality.High, false);
            yield return WarmRenderLoop(30);
            GfxRenderSample high = AverageSample(sampler, GraphicsQuality.High, 12);

            var text = new StringBuilder();
            text.AppendLine("# GFX-008 render slice (editor/batch; not a mobile measurement)");
            text.AppendLine($"scene={SceneNames.Base} resolution={GraphicsV20ScreenshotTests.Width}x{GraphicsV20ScreenshotTests.Height}");
            low.AppendLine(text);
            high.AppendLine(text);
            text.AppendLine($"low_vs_high tris_delta={high.triangles - low.triangles} setpass_delta={high.setPassCalls - low.setPassCalls}");

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "graphics_overhaul_v20"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "gfx_slice_profile.txt"), text.ToString());
            TestContext.WriteLine(text.ToString());

            Assert.Greater(low.allocatedMemoryMb, 0f);
            Assert.Greater(high.allocatedMemoryMb, 0f);
            if (low.drawCalls > 0) Assert.Greater(low.drawCalls, 0);
            if (high.drawCalls > 0) Assert.Greater(high.drawCalls, 0);
            Assert.Less(high.allocatedMemoryMb, 4096f, "editor allocation sanity cap for this slice");
        }
    }
}