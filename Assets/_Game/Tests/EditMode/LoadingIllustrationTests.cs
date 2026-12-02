using Deadzone.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>7.txt §33: the loading screen rotates three painted background variants without shipping art files.</summary>
    public sealed class LoadingIllustrationTests
    {
        [Test]
        public void Variants_AreDistinctAndFullyPainted()
        {
            Color[] dusk = LoadingIllustration.VariantPixels(0);
            Color[] night = LoadingIllustration.VariantPixels(1);
            Color[] storm = LoadingIllustration.VariantPixels(2);
            Assert.AreEqual(LoadingIllustration.Width * LoadingIllustration.Height, dusk.Length);
            Assert.AreEqual(dusk.Length, night.Length);
            Assert.AreEqual(dusk.Length, storm.Length);

            int nightDiff = 0, stormDiff = 0;
            for (int i = 0; i < dusk.Length; i += 37)
            {
                if (dusk[i] != night[i]) nightDiff++;
                if (dusk[i] != storm[i]) stormDiff++;
            }
            Assert.Greater(nightDiff, 100, "night must differ from the default dusk paint");
            Assert.Greater(stormDiff, 100, "storm must differ from the default dusk paint");
        }

        [Test]
        public void NightVariant_IsDarkerThanDusk()
        {
            Color[] dusk = LoadingIllustration.VariantPixels(0);
            Color[] night = LoadingIllustration.VariantPixels(1);
            float duskLuma = 0, nightLuma = 0;
            for (int i = 0; i < dusk.Length; i++)
            {
                duskLuma += 0.2126f * dusk[i].r + 0.7152f * dusk[i].g + 0.0722f * dusk[i].b;
                nightLuma += 0.2126f * night[i].r + 0.7152f * night[i].g + 0.0722f * night[i].b;
            }
            Assert.Less(nightLuma, duskLuma, "the night background is darker");
        }

        [Test]
        public void VariantFor_MapsNightAndStorm()
        {
            Assert.AreEqual(0, LoadingIllustration.VariantFor(12 * 3600, Deadzone.World.WorldWeather.Clear));
            Assert.AreEqual(1, LoadingIllustration.VariantFor(0, Deadzone.World.WorldWeather.Clear));
            Assert.AreEqual(2, LoadingIllustration.VariantFor(12 * 3600, Deadzone.World.WorldWeather.Storm));
            Assert.AreEqual(2, LoadingIllustration.VariantFor(0, Deadzone.World.WorldWeather.Storm));
        }

        [Test]
        public void Textures_AreCachedAndOutOfRangeClamps()
        {
            Texture2D dusk = LoadingIllustration.Create(0);
            Assert.IsNotNull(dusk);
            Assert.AreEqual(LoadingIllustration.Width, dusk.width);
            Assert.AreEqual(LoadingIllustration.Height, dusk.height);
            Assert.AreSame(dusk, LoadingIllustration.Create(0), "the texture is painted once");
            Assert.AreSame(LoadingIllustration.Create(2), LoadingIllustration.Create(99));
            Assert.AreSame(LoadingIllustration.Create(0), LoadingIllustration.Create(-5));
        }
    }
}
