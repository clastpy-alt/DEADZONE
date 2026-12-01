using Deadzone.Visuals;
using Deadzone.World;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>WM.08: day/night values, deterministic weather and quality budgets.</summary>
    public sealed class WorldEnvironmentTests
    {
        [SetUp]
        public void SetUp() => WorldSettings.Reset();

        [TearDown]
        public void TearDown() => WorldSettings.Reset();

        [Test]
        public void DayNight_FractionsAndNightFlag()
        {
            Assert.AreEqual(0.5f, WorldTimeOfDay.Fraction(12 * 3600), 1e-5f);
            Assert.IsTrue(WorldTimeOfDay.IsNight(2 * 3600));
            Assert.IsFalse(WorldTimeOfDay.IsNight(12 * 3600));
            Assert.IsTrue(WorldTimeOfDay.IsNight(21 * 3600));
            Assert.IsFalse(WorldTimeOfDay.IsNight(6 * 3600), "sunrise is the boundary");
        }

        [Test]
        public void SunAngleAndIntensity_MatchTheDay()
        {
            Assert.AreEqual(0f, WorldTimeOfDay.SunAngle(6 * 3600), 1e-3f);
            Assert.AreEqual(90f, WorldTimeOfDay.SunAngle(12 * 3600), 1e-3f);
            Assert.AreEqual(1f, WorldTimeOfDay.SunIntensity(12 * 3600), 1e-3f);
            Assert.AreEqual(0f, WorldTimeOfDay.SunIntensity(0), 1e-3f);
        }

        [Test]
        public void Ambient_IsColdAtNight_AndNeutralAtNoon()
        {
            Color night = WorldTimeOfDay.Ambient(1 * 3600);
            Color noon = WorldTimeOfDay.Ambient(12 * 3600);
            Assert.Greater(night.b, night.r, "blue night");
            Assert.AreEqual(noon.r, noon.b, 0.1f, "neutral daylight");
        }

        [Test]
        public void Weather_IsDeterministicWithinASlot()
        {
            long slotStart = (1_700_012_345 / WorldWeatherService.SlotSeconds) * WorldWeatherService.SlotSeconds;
            foreach (WorldBiome biome in WorldRegions.All)
            {
                WorldWeather weather = WorldWeatherService.WeatherAt(biome, slotStart);
                Assert.AreEqual(weather, WorldWeatherService.WeatherAt(biome, slotStart + 60), "same slot");
                Assert.AreEqual(WorldWeatherService.IntensityAt(biome, slotStart), WorldWeatherService.IntensityAt(biome, slotStart + 60), 1e-6f);
                if (weather == WorldWeather.Clear) Assert.AreEqual(0f, WorldWeatherService.IntensityAt(biome, slotStart), 1e-6f);
                else Assert.Greater(WorldWeatherService.IntensityAt(biome, slotStart), 0f);
            }
        }

        [Test]
        public void FrozenFrontier_OnlySnowsOrClears()
        {
            for (long slot = 0; slot < 100; slot++)
            {
                WorldWeather weather = WorldWeatherService.WeatherAt(WorldBiome.FrozenFrontier, slot * WorldWeatherService.SlotSeconds);
                Assert.IsTrue(weather == WorldWeather.Snow || weather == WorldWeather.Clear, weather.ToString());
            }
        }

        [Test]
        public void QualityBudgets_GrowWithTheSetting()
        {
            WorldQualityBudget low = WorldQualityBudget.For(GraphicsQuality.Low);
            WorldQualityBudget medium = WorldQualityBudget.For(GraphicsQuality.Medium);
            WorldQualityBudget high = WorldQualityBudget.For(GraphicsQuality.High);
            Assert.Less(low.ChunkRadius, medium.ChunkRadius);
            Assert.Less(medium.ChunkRadius, high.ChunkRadius);
            Assert.Less(low.NaturePropsPerChunk, medium.NaturePropsPerChunk);
            Assert.Less(medium.NaturePropsPerChunk, high.NaturePropsPerChunk);
            Assert.Less(low.MaxParticles, medium.MaxParticles);
            Assert.Less(medium.MaxParticles, high.MaxParticles);
            Assert.IsFalse(low.Shadows);
            Assert.IsTrue(medium.Shadows);
            Assert.IsFalse(low.WeatherEffects);
        }
    }
}
