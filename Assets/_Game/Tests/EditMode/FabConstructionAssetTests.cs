using System.Collections.Generic;
using Deadzone.Buildings;
using Deadzone.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>
    /// Quality gate for the licensed Construction props. They are not in git (license), so on a clean clone the
    /// asset checks report Ignored, never Passed. The import-rule checks always run.
    /// </summary>
    public sealed class FabConstructionAssetTests
    {
        private const int MaxTrianglesPerProp = 30000;
        private const int MaxTrianglesPerSite = 120000;
        private const string UrpLitShader = "Universal Render Pipeline/Lit";

        [TestCase("Assets/_Game/Art/Fab/Construction/X/TX_Crate_01a_MS.png", true)]
        [TestCase("Assets/_Game/Art/Fab/Construction/X/TX_Crate_01a_AO.png", true)]
        [TestCase("Assets/_Game/Art/Fab/Construction/X/TX_Crate_01a_DISP.png", true)]
        [TestCase("Assets/_Game/Art/Fab/Construction/X/TX_Crate_01a_ALB.png", false)]
        [TestCase("Assets/_Game/Art/Fab/Construction/X/TX_Crate_01a_NRM.png", false)]
        public void ImportRules_ClassifyPackedDataMaps(string path, bool isData)
        {
            Assert.AreEqual(isData, FabConstructionImportRules.IsDataMap(path));
        }

        [Test]
        public void ImportRules_RecogniseNormalMaps()
        {
            Assert.IsTrue(FabConstructionImportRules.IsNormalMap("a/TX_Rebar_01a_NRM.png"));
            Assert.IsFalse(FabConstructionImportRules.IsNormalMap("a/TX_Rebar_01a_ALB.png"));
        }

        private static ConstructionDressingSet LoadSetOrIgnore()
        {
            var set = AssetDatabase.LoadAssetAtPath<ConstructionDressingSet>(FabConstructionDressing.SetPath);
            if (set == null) Assert.Ignore("Licensed Construction props not installed (git-ignored): run Tools > DEADZONE > Fab > Build Construction Dressing Set.");
            return set;
        }

        private static IEnumerable<GameObject> AllProps(ConstructionDressingSet set)
        {
            foreach (GameObject p in set.perimeterProps) yield return p;
            foreach (GameObject p in set.materialProps) yield return p;
        }

        [Test]
        public void DressingSet_HasNoMissingPrefabs()
        {
            var set = LoadSetOrIgnore();
            Assert.Greater(set.perimeterProps.Length, 0);
            Assert.Greater(set.materialProps.Length, 0);
            foreach (GameObject prop in AllProps(set)) Assert.IsNotNull(prop, "missing prefab reference in the dressing set");
        }

        [Test]
        public void EveryPropMaterial_IsUrpLit_WithABaseMap_NoPinkMaterials()
        {
            var set = LoadSetOrIgnore();
            foreach (GameObject prop in AllProps(set))
            foreach (Renderer renderer in prop.GetComponentsInChildren<Renderer>(true))
            foreach (Material material in renderer.sharedMaterials)
            {
                Assert.IsNotNull(material, $"{prop.name} has an empty material slot");
                Assert.AreEqual(UrpLitShader, material.shader.name, $"{prop.name}/{material.name} is not URP Lit (would render pink)");
                Assert.IsNotNull(material.GetTexture("_BaseMap"), $"{prop.name}/{material.name} has no base colour texture");
            }
        }

        [Test]
        public void PackedDataMaps_AreImportedLinear_AndWithinSizeBudget()
        {
            var set = LoadSetOrIgnore();
            int checkedMaps = 0;
            foreach (GameObject prop in AllProps(set))
            foreach (Renderer renderer in prop.GetComponentsInChildren<Renderer>(true))
            foreach (Material material in renderer.sharedMaterials)
            foreach (string slot in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" })
            {
                Texture texture = material != null && material.HasProperty(slot) ? material.GetTexture(slot) : null;
                if (texture == null) continue;
                string path = AssetDatabase.GetAssetPath(texture);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, path);
                bool data = FabConstructionImportRules.IsDataMap(path);
                if (data) Assert.IsFalse(importer.sRGBTexture, $"{path} is a packed data map and must be linear");
                Assert.LessOrEqual(importer.maxTextureSize, data ? FabConstructionImportRules.DataMaxSize : FabConstructionImportRules.ColourMaxSize, path);
                Assert.LessOrEqual(Mathf.Max(texture.width, texture.height), FabConstructionImportRules.ColourMaxSize, path);
                checkedMaps++;
            }
            Assert.Greater(checkedMaps, 0, "no textures were checked");
        }

        [Test]
        public void TriangleBudget_PerProp_AndPerSite()
        {
            var set = LoadSetOrIgnore();
            int worstSite = 0;
            var perimeterTris = new List<int>();
            var materialTris = new List<int>();
            foreach (GameObject p in set.perimeterProps) perimeterTris.Add(Triangles(p));
            foreach (GameObject p in set.materialProps) materialTris.Add(Triangles(p));
            for (int i = 0; i < set.perimeterCount && perimeterTris.Count > 0; i++) worstSite += perimeterTris[i % perimeterTris.Count];
            for (int i = 0; i < set.materialCount && materialTris.Count > 0; i++) worstSite += materialTris[i % materialTris.Count];

            foreach (GameObject prop in AllProps(set))
                Assert.LessOrEqual(Triangles(prop), MaxTrianglesPerProp, $"{prop.name} LOD0 is over the per-prop budget");
            Assert.LessOrEqual(worstSite, MaxTrianglesPerSite, "one construction site is over the LOD0 triangle budget");
        }

        private static int Triangles(GameObject prefab)
        {
            int total = 0;
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null) continue;
                for (int s = 0; s < mesh.subMeshCount; s++) total += (int)mesh.GetIndexCount(s) / 3;
            }
            return total;
        }
    }
}
