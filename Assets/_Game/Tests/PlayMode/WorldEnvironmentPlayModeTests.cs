using System;
using System.Collections;
using System.IO;
using Deadzone.Buildings;
using Deadzone.Core;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>
    /// 7.txt §23: the real Base scene receives the day/night presenter, night stays readable, and
    /// actual day/night frames are written to Docs/Screenshots/world_environment for visual evidence.
    /// </summary>
    public sealed class WorldEnvironmentPlayModeTests
    {
        private sealed class TestClock : IGameClock
        {
            public long Now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            public long UtcNowSeconds => Now;
        }

        private string saveDirectory;
        private TestClock clock;

        [SetUp]
        public void SetUp()
        {
            saveDirectory = Path.Combine(Path.GetTempPath(), "deadzone-env-" + Guid.NewGuid().ToString("N"));
            clock = new TestClock();
            Game.ResetForTests(saveDirectory, clock);
            WorldEnvironmentPresenter.Enabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            WorldEnvironmentPresenter.Enabled = true;
            Game.ResetForTests(null, null);
            if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
        }

        private static Light FindSun()
        {
            foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) return light;
            return null;
        }

        private static Color32[] RenderFrame(Camera camera)
        {
            var rt = new RenderTexture(1080, 1920, 24);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var frame = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            frame.Apply();
            Color32[] pixels = frame.GetPixels32();
            camera.targetTexture = null;
            RenderTexture.active = previous;
            UnityEngine.Object.Destroy(frame);
            rt.Release();
            UnityEngine.Object.Destroy(rt);
            return pixels;
        }

        private static float MeanLuma(Color32[] pixels)
        {
            double sum = 0;
            foreach (Color32 c in pixels) sum += 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;
            return (float)(sum / pixels.Length / 255.0);
        }

        [UnityTest]
        public IEnumerator BaseScene_DayIsBrighterThanNight_AndFramesAreWritten()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            Assert.IsNotNull(load, "Base scene must be in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            WorldEnvironmentPresenter presenter = WorldEnvironmentPresenter.Instance;
            Assert.IsNotNull(presenter, "the WM.08 presenter exists after the Base scene loads");
            Light sun = FindSun();
            Assert.IsNotNull(sun, "Base has a directional light");

            // Freeze automatic updates so the captured frames are deterministic.
            WorldEnvironmentPresenter.Enabled = false;
            presenter.Apply(12 * 3600);
            float dayIntensity = sun.intensity;
            Color32[] dayFrame = RenderFrame(Camera.main);
            presenter.Apply(0);
            float nightIntensity = sun.intensity;
            Color32[] nightFrame = RenderFrame(Camera.main);

            Assert.Greater(dayIntensity, nightIntensity, "the sun is dimmer at night");
            Assert.Greater(nightIntensity, 0.4f, "night stays playable");
            float dayLuma = MeanLuma(dayFrame);
            float nightLuma = MeanLuma(nightFrame);
            Assert.Greater(dayLuma, nightLuma, "the night frame is actually darker");
            Assert.Greater(nightLuma, 0.01f, "the night frame is not black");

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "world_environment"));
            Directory.CreateDirectory(folder);
            WritePng(folder, "01_day.png", dayFrame);
            WritePng(folder, "02_night.png", nightFrame);
        }

        [UnityTest]
        public IEnumerator RainWeather_EmitsParticles_AndStaysUrpClean()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync(SceneNames.Base);
            Assert.IsNotNull(load, "Base scene must be in Build Settings");
            while (!load.isDone) yield return null;
            yield return null;
            yield return null;

            WorldEnvironmentPresenter presenter = WorldEnvironmentPresenter.Instance;
            Assert.IsNotNull(presenter, "the WM.08 presenter exists");
            WorldEnvironmentPresenter.Enabled = false; // stop the automatic slot from overriding the forced state
            presenter.ForceWeatherForTests(WorldWeather.Rain, 1f);
            yield return new WaitForSecondsRealtime(0.8f);

            Assert.IsTrue(presenter.WeatherActive, "the rain system is visible");
            Assert.Greater(presenter.WeatherParticleCount, 0, "rain particles are alive");
            Assert.IsTrue(presenter.WeatherAudioActive, "the rain loop is playing");
            Assert.IsNotNull(presenter.WeatherMaterial, "the weather system has a material");
            StringAssert.Contains("Universal Render Pipeline", presenter.WeatherMaterial.shader.name,
                "weather particles must not use the magenta built-in default material");

            Color32[] frame = RenderFrame(Camera.main);
            int magenta = 0;
            foreach (Color32 c in frame)
                if (c.r > 200 && c.b > 200 && c.g < 64) magenta++;
            Assert.AreEqual(0, magenta, "no magenta weather pixels");

            presenter.ForceWeatherForTests(WorldWeather.Clear, 0f);
            yield return null;
            Assert.IsFalse(presenter.WeatherActive, "clear weather stops the particles");
            Assert.IsFalse(presenter.WeatherAudioActive, "clear weather stops the rain loop");
        }

        private static void WritePng(string folder, string name, Color32[] pixels)
        {
            var texture = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(folder, name), texture.EncodeToPNG());
            UnityEngine.Object.Destroy(texture);
        }
    }
}
