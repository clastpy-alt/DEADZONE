using Deadzone.Core;
using Deadzone.UI;
using NUnit.Framework;

namespace Deadzone.Tests
{
    /// <summary>7.txt §31: the cinematic prologue has five localized panels with valid art variants.</summary>
    public sealed class IntroCinematicTests
    {
        [Test]
        public void Scenes_AreLocalizedAndUseExistingArtVariants()
        {
            Assert.GreaterOrEqual(IntroCinematic.Scenes.Length, 5);
            foreach (IntroSceneDef scene in IntroCinematic.Scenes)
            {
                Assert.IsTrue(Loc.Has(scene.TitleKey), scene.TitleKey);
                Assert.IsTrue(Loc.Has(scene.BodyKey), scene.BodyKey);
                Assert.That(scene.ArtVariant, Is.InRange(0, LoadingIllustration.VariantCount - 1));
            }
        }

        [Test]
        public void SkipText_IsLocalized()
        {
            Assert.IsTrue(Loc.Has("intro.skip"));
            Assert.IsTrue(Loc.Has("login.cinematic"));
        }
    }
}
