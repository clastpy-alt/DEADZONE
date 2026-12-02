using Deadzone.Alliance;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>2.txt §3: preset alliance emblems are painted in code and differ by shape/colour.</summary>
    public sealed class AllianceEmblemArtTests
    {
        [Test]
        public void ShapePixels_AreSolidInside_AndTransparentOutside()
        {
            Color32[] pixels = AllianceEmblemArt.BuildPixels(0, 0);
            Color32 center = pixels[AllianceEmblemArt.Size / 2 * AllianceEmblemArt.Size + AllianceEmblemArt.Size / 2];
            Color32 corner = pixels[0];
            Assert.AreEqual((byte)255, center.a);
            Assert.AreEqual((byte)0, corner.a);
        }

        [Test]
        public void ShapesAndColors_AreVisiblyDifferent()
        {
            Color32[] circle = AllianceEmblemArt.BuildPixels(0, 0);
            Color32[] star = AllianceEmblemArt.BuildPixels(4, 0);
            int different = 0;
            for (int i = 0; i < circle.Length; i++) if (circle[i].a != star[i].a) different++;
            Assert.Greater(different, 100, "circle and star silhouettes differ");

            Color32[] red = AllianceEmblemArt.BuildPixels(0, 1);
            int center = (AllianceEmblemArt.Size / 2) * AllianceEmblemArt.Size + AllianceEmblemArt.Size / 2;
            Assert.AreNotEqual(circle[center], red[center]);
        }

        [Test]
        public void Sprite_IsCreatedAndCached()
        {
            Sprite first = AllianceEmblemArt.Get(3, 5);
            Assert.IsNotNull(first);
            Assert.AreSame(first, AllianceEmblemArt.Get(3, 5), "sprites are cached per shape/colour");
        }
    }
}
