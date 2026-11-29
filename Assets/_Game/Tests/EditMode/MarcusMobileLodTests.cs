using System.Linq;
using Deadzone.EditorTools;
using Deadzone.Heroes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>DZ-006 mobile Marcus: greedy budget rule, tier budgets, intact rig on every LOD, original untouched.</summary>
    public sealed class MarcusMobileLodTests
    {
        [Test]
        public void Greedy_ReachesTheTarget_LargestPartFirst()
        {
            var tris = new[] { new[] { 1000, 500, 250 }, new[] { 300, 150, 75 } };
            int[] levels = MarcusMobileLodTools.ChooseLevels(tris, new[] { false, false }, 800, 9);
            Assert.AreEqual(new[] { 1, 0 }, levels, "only the biggest part is reduced when one step is enough");
            int[] tighter = MarcusMobileLodTools.ChooseLevels(tris, new[] { false, false }, 700, 9);
            Assert.AreEqual(new[] { 2, 0 }, tighter, "500+300 is still over 700, so the (still) biggest part steps again");
            Assert.LessOrEqual(tris[0][tighter[0]] + tris[1][tighter[1]], 700);
        }

        [Test]
        public void Greedy_ProtectsTheHead_AndStopsWhenNothingIsLeft()
        {
            var tris = new[] { new[] { 400, 200, 100 }, new[] { 1000, 500, 250 } };
            int[] levels = MarcusMobileLodTools.ChooseLevels(tris, new[] { true, false }, 300, 0);
            Assert.AreEqual(0, levels[0], "head kept at full detail on this tier");
            Assert.AreEqual(2, levels[1], "body reduced as far as it goes instead");
        }

        private static GameObject MobileOrIgnore()
        {
            var mobile = AssetDatabase.LoadAssetAtPath<GameObject>(MarcusMobileLodTools.MobilePrefab);
            if (mobile == null) Assert.Ignore("Mobile Marcus not built (licensed, git-ignored): Tools > DEADZONE > Fab > Build Mobile Marcus (LOD).");
            return mobile;
        }

        private static int Tris(Renderer r)
        {
            Mesh m = ((SkinnedMeshRenderer)r).sharedMesh;
            return Enumerable.Range(0, m.subMeshCount).Sum(i => (int)m.GetIndexCount(i) / 3);
        }

        [Test]
        public void TierBudgets_Hold_OnTheLodGroup()
        {
            LOD[] lods = MobileOrIgnore().GetComponent<LODGroup>().GetLODs();
            Assert.AreEqual(3, lods.Length);
            for (int t = 0; t < 3; t++)
            {
                int total = lods[t].renderers.Sum(Tris);
                TestContext.WriteLine($"LOD{t}: {total} triangles");
                Assert.LessOrEqual(total, MarcusMobileLodTools.TierTargets[t], $"LOD{t} budget");
            }
            Assert.Greater(lods[0].renderers.Sum(Tris), lods[1].renderers.Sum(Tris));
            Assert.Greater(lods[1].renderers.Sum(Tris), lods[2].renderers.Sum(Tris));
        }

        [Test]
        public void EveryLod_UsesTheSameSkeleton_WithValidSkinning()
        {
            LOD[] lods = MobileOrIgnore().GetComponent<LODGroup>().GetLODs();
            for (int i = 0; i < lods[0].renderers.Length; i++)
            {
                var lod0 = (SkinnedMeshRenderer)lods[0].renderers[i];
                for (int t = 0; t < 3; t++)
                {
                    var r = (SkinnedMeshRenderer)lods[t].renderers[i];
                    Assert.IsTrue(r.bones.All(b => b != null), $"{r.name}: no missing bones");
                    CollectionAssert.AreEqual(lod0.bones, r.bones, $"{r.name}: same bones in the same order as LOD0");
                    Assert.AreEqual(r.bones.Length, r.sharedMesh.bindposes.Length, $"{r.name}: one bind pose per bone");
                    Assert.AreEqual(r.sharedMesh.vertexCount, r.sharedMesh.GetBonesPerVertex().Length, $"{r.name}: every vertex is skinned");
                    Assert.Greater(r.sharedMesh.GetAllBoneWeights().Length, 0);
                }
            }
        }

        [Test]
        public void HumanoidAvatar_HeroLink_AndTheOriginalAreKept()
        {
            GameObject mobile = MobileOrIgnore();
            var premium = AssetDatabase.LoadAssetAtPath<GameObject>(FabPremiumModels.MarcusPrefab);
            Animator a = mobile.GetComponentInChildren<Animator>(true), p = premium.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(a.avatar);
            Assert.IsTrue(a.avatar.isHuman, "humanoid avatar kept: shared animations still play");
            Assert.AreSame(p.avatar, a.avatar);
            Assert.AreSame(p.runtimeAnimatorController, a.runtimeAnimatorController);
            Assert.AreEqual(128551, FabPremiumModels.Triangles(premium), "the premium preview model is untouched");
            var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(FabPremiumModels.MarcusHero);
            Assert.AreSame(mobile, hero.mobileModelPrefab);
            Assert.AreSame(mobile, hero.PreviewModelFor(true), "mobile / LOW gets the mobile copy");
            Assert.AreSame(premium, hero.PreviewModelFor(false), "desktop MEDIUM/HIGH keeps the premium model");
            SkinnedMeshRenderer body = premium.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.sharedMesh != null);
            string fbx = AssetDatabase.GetAssetPath(body.sharedMesh);
            var importer = AssetImporter.GetAtPath(fbx) as ModelImporter;
            Assert.IsNotNull(importer, fbx);
            Assert.IsFalse(importer.isReadable, "vendor FBX Read/Write restored after generation");
        }
    }
}
