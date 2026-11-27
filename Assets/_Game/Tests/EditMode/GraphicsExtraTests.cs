using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>PHASE 10 options: Ultra quality and the 30/60 FPS choice (targets only - nothing here measures a device).</summary>
    public sealed class GraphicsExtraTests
    {
        private int savedFps;

        [SetUp]
        public void SetUp() => savedFps = PlayerPrefs.GetInt(GraphicsSettingsService.FpsPrefKey, 0);

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.SetInt(GraphicsSettingsService.FpsPrefKey, savedFps);
            PlayerPrefs.Save();
        }

        [Test]
        public void FourQualityPresetsExistAndUltraIsTheLongestRange()
        {
            Assert.AreEqual(4, System.Enum.GetValues(typeof(GraphicsQuality)).Length);
            GraphicsProfile high = GraphicsProfile.Fallback(GraphicsQuality.High);
            GraphicsProfile ultra = GraphicsProfile.Fallback(GraphicsQuality.Ultra);
            Assert.AreEqual(GraphicsQuality.Ultra, ultra.quality);
            Assert.Greater(ultra.lodBias, high.lodBias);
            Assert.AreEqual(60, ultra.targetFrameRate);
            Assert.IsTrue(ultra.softShadows);
        }

        [Test]
        public void StoredQualityValuesStayStable()
        {
            Assert.AreEqual(0, (int)GraphicsQuality.Low);
            Assert.AreEqual(1, (int)GraphicsQuality.Medium);
            Assert.AreEqual(2, (int)GraphicsQuality.High);
            Assert.AreEqual(3, (int)GraphicsQuality.Ultra);
        }

        [Test]
        public void FrameRateChoice_IsOnly30Or60OtherwiseFollowsThePreset()
        {
            PlayerPrefs.SetInt(GraphicsSettingsService.FpsPrefKey, 0);
            GraphicsProfile low = GraphicsProfile.Fallback(GraphicsQuality.Low);
            Assert.AreEqual(0, GraphicsSettingsService.FrameRateChoice);
            Assert.AreEqual(low.targetFrameRate, GraphicsSettingsService.EffectiveFrameRate(low));

            PlayerPrefs.SetInt(GraphicsSettingsService.FpsPrefKey, 60);
            Assert.AreEqual(60, GraphicsSettingsService.EffectiveFrameRate(low));
            PlayerPrefs.SetInt(GraphicsSettingsService.FpsPrefKey, 30);
            Assert.AreEqual(30, GraphicsSettingsService.EffectiveFrameRate(GraphicsProfile.Fallback(GraphicsQuality.High)));
            PlayerPrefs.SetInt(GraphicsSettingsService.FpsPrefKey, 144);
            Assert.AreEqual(0, GraphicsSettingsService.FrameRateChoice, "an unsupported value is ignored");
        }

        [Test]
        public void SetFrameRate_StoresOnlyValidChoices()
        {
            GraphicsSettingsService.SetFrameRate(60);
            Assert.AreEqual(60, GraphicsSettingsService.FrameRateChoice);
            GraphicsSettingsService.SetFrameRate(45);
            Assert.AreEqual(0, GraphicsSettingsService.FrameRateChoice);
        }
    }
}
