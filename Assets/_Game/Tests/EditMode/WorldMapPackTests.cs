using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// The map pack (Resources/WorldMapPack) keeps the emissive and transparent shader variants in player builds. Without it a build rendered the
    /// mist as an opaque grey sheet over the whole map. Run Tools/DEADZONE/Setup World Map Pack when this fails.
    /// </summary>
    public sealed class WorldMapPackTests
    {
        [Test]
        public void EveryMapMaterialIsSavedInThePack()
        {
            foreach (string key in WorldMapMaterials.AllKeys)
                Assert.IsNotNull(Resources.Load<Material>(WorldMapMaterials.PackFolder + key), "missing map pack material " + key);
        }

        [Test]
        public void PackMist_IsTransparent_AndTerrainIsEmissive()
        {
            Material mist = Resources.Load<Material>(WorldMapMaterials.PackFolder + "mist");
            Assert.IsNotNull(mist);
            Assert.IsTrue(mist.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"), "mist keeps the transparent variant");
            Assert.AreEqual((int)UnityEngine.Rendering.RenderQueue.Transparent, mist.renderQueue);
            Material terrain = Resources.Load<Material>(WorldMapMaterials.PackFolder + "terrain");
            Assert.IsTrue(terrain.IsKeywordEnabled("_EMISSION"), "terrain keeps the emissive variant");
        }

        [Test]
        public void MaterialsFromThePack_AreInstances_NotTheSharedAssets()
        {
            var materials = new WorldMapMaterials();
            try
            {
                Material a = materials.Get("flame");
                Assert.IsTrue(materials.UsingPack);
                Assert.AreNotSame(Resources.Load<Material>(WorldMapMaterials.PackFolder + "flame"), a, "pulsing the glow must not edit the asset");
                Assert.IsNotNull(materials.Mist(new Texture2D(2, 2)), "mist exists when the pack does");
            }
            finally { materials.Dispose(); }
        }
    }
}
