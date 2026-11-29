using Deadzone.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>Vendor "Standard" materials become URP/Lit with the same maps; other shaders are left alone (the tool is safe to run twice).</summary>
    public sealed class FabMaterialConverterTests
    {
        private Material material;
        private Texture2D albedo, normal, metallic, emission;

        [SetUp]
        public void SetUp()
        {
            albedo = new Texture2D(4, 4); normal = new Texture2D(4, 4); metallic = new Texture2D(4, 4); emission = new Texture2D(4, 4);
            material = new Material(Shader.Find("Standard"));
            material.SetTexture("_MainTex", albedo);
            material.SetColor("_Color", new Color(0.5f, 0.6f, 0.7f, 1f));
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 0.8f);
            material.SetTexture("_MetallicGlossMap", metallic);
            material.SetFloat("_GlossMapScale", 0.7f);
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_EmissionColor", Color.red);
            material.EnableKeyword("_EMISSION");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(material);
            Object.DestroyImmediate(albedo); Object.DestroyImmediate(normal); Object.DestroyImmediate(metallic); Object.DestroyImmediate(emission);
        }

        [Test]
        public void StandardMaterial_BecomesUrpLit_WithItsMapsAndValues()
        {
            Assume.That(Shader.Find(FabMaterialConverter.UrpLit), Is.Not.Null, "URP is the project pipeline");
            Assert.IsTrue(FabMaterialConverter.Convert(material));
            Assert.AreEqual(FabMaterialConverter.UrpLit, material.shader.name);
            Assert.AreSame(albedo, material.GetTexture("_BaseMap"));
            Assert.AreEqual(new Color(0.5f, 0.6f, 0.7f, 1f), material.GetColor("_BaseColor"));
            Assert.AreSame(normal, material.GetTexture("_BumpMap"));
            Assert.AreEqual(0.8f, material.GetFloat("_BumpScale"), 1e-4f);
            Assert.AreSame(metallic, material.GetTexture("_MetallicGlossMap"));
            Assert.AreEqual(0.7f, material.GetFloat("_Smoothness"), 1e-4f, "smoothness comes from the gloss map scale when a metallic map is present");
            Assert.AreSame(emission, material.GetTexture("_EmissionMap"));
            Assert.IsTrue(material.IsKeywordEnabled("_NORMALMAP"));
            Assert.IsTrue(material.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
            Assert.IsTrue(material.IsKeywordEnabled("_EMISSION"));
        }

        [Test]
        public void SecondRun_DoesNothing()
        {
            Assume.That(Shader.Find(FabMaterialConverter.UrpLit), Is.Not.Null);
            Assert.IsTrue(FabMaterialConverter.Convert(material));
            Assert.IsFalse(FabMaterialConverter.Convert(material), "an URP material is never converted again");
            Assert.IsFalse(FabMaterialConverter.Convert(null));
        }
    }
}
