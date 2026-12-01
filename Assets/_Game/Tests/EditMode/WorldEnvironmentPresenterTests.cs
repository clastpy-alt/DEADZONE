using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>7.txt §23: day/night must stay readable and must not change gameplay.</summary>
    public sealed class WorldEnvironmentPresenterTests
    {
        private const long Noon = 12 * 3600;
        private const long Midnight = 0;

        private Color savedAmbient;
        private Color savedFog;
        private float savedFogDensity;
        private GameObject lightObject;

        [SetUp]
        public void SetUp()
        {
            savedAmbient = RenderSettings.ambientLight;
            savedFog = RenderSettings.fogColor;
            savedFogDensity = RenderSettings.fogDensity;
            lightObject = null;
        }

        [TearDown]
        public void TearDown()
        {
            RenderSettings.ambientLight = savedAmbient;
            RenderSettings.fogColor = savedFog;
            RenderSettings.fogDensity = savedFogDensity;
            if (lightObject != null) Object.DestroyImmediate(lightObject);
        }

        [Test]
        public void SunScale_KeepsAReadableNightFloor()
        {
            Assert.AreEqual(1f, WorldEnvironmentPresenter.SunScale(Noon), 0.001f);
            Assert.AreEqual(0.60f, WorldEnvironmentPresenter.SunScale(Midnight), 0.001f);
            Assert.Greater(WorldEnvironmentPresenter.SunScale(7 * 3600), 0.60f, "early morning is brighter than night");
            Assert.Less(WorldEnvironmentPresenter.SunScale(7 * 3600), 1f);
        }

        [Test]
        public void AmbientAtNight_IsDarkButNotBlack()
        {
            Color authored = new Color(0.23f, 0.28f, 0.33f);
            Color night = WorldEnvironmentPresenter.AmbientFor(Midnight, authored);
            Color day = WorldEnvironmentPresenter.AmbientFor(Noon, authored);
            Assert.AreNotEqual(night, day);
            Assert.Greater(night.r + night.g + night.b, 0.5f, "night ambient stays readable");
            Assert.Less(night.r + night.g + night.b, day.r + day.g + day.b, "night is darker than noon");
        }

        [Test]
        public void FogScale_ThickensAtNight()
        {
            Assert.AreEqual(1.15f, WorldEnvironmentPresenter.FogScale(Midnight), 0.001f);
            Assert.AreEqual(1f, WorldEnvironmentPresenter.FogScale(Noon), 0.001f);
        }

        [Test]
        public void ApplyAtNoon_KeepsAuthoredIntensity_AndMidnightDimsIt()
        {
            lightObject = new GameObject("TestSun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            var presenter = lightObject.AddComponent<WorldEnvironmentPresenter>();
            presenter.BindForTests(light);

            presenter.Apply(Noon);
            Assert.AreEqual(1.1f, light.intensity, 0.01f);

            presenter.Apply(Midnight);
            Assert.AreEqual(0.66f, light.intensity, 0.01f);
            Assert.Greater(light.intensity, 0.5f, "night light never drops to unplayable levels");
        }
    }
}
