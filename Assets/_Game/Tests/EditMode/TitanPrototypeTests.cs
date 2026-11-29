using System.Linq;
using Deadzone.EditorTools;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deadzone.Tests
{
    /// <summary>GFX-006 TITAN HUNT visual prototype: bounded procedural idle, untouched vendor assets, licensed-asset gate.</summary>
    public sealed class TitanPrototypeTests
    {
        [Test]
        public void IdleOffsets_StaySmall_ForEveryRule()
        {
            foreach (TitanIdleMotion.Rule rule in TitanIdleMotion.Rules)
                for (float t = 0f; t < 10f; t += 0.137f)
                {
                    Vector3 o = TitanIdleMotion.Offset(rule, t, 3.4f);
                    Assert.LessOrEqual(Mathf.Max(Mathf.Abs(o.x), Mathf.Abs(o.y), Mathf.Abs(o.z)), TitanIdleMotion.MaxAngle, rule.bone);
                }
        }

        [Test]
        public void Idle_MovesOnlyNamedBones_AndRestoresTheRestPose()
        {
            var root = new GameObject("rig");
            var spine = new GameObject("spine_02.x").transform; spine.SetParent(root.transform);
            var head = new GameObject("head.x").transform; head.SetParent(spine);
            var other = new GameObject("thigh_stretch.l").transform; other.SetParent(root.transform);
            spine.localRotation = Quaternion.Euler(10f, 0f, 0f);
            Quaternion spineRest = spine.localRotation, otherRest = other.localRotation;
            try
            {
                var idle = root.AddComponent<TitanIdleMotion>();
                idle.Bind();
                Assert.AreEqual(2, idle.BoundBones);
                idle.Apply(0.8f);
                Assert.Greater(Quaternion.Angle(spineRest, spine.localRotation), 0.01f, "spine breathes");
                Assert.LessOrEqual(Quaternion.Angle(spineRest, spine.localRotation), TitanIdleMotion.MaxAngle * 1.8f);
                Assert.AreEqual(otherRest, other.localRotation, "unnamed bones are never moved");
                idle.RestorePose();
                Assert.Less(Quaternion.Angle(spineRest, spine.localRotation), 1e-3f, "rest pose restored");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static GameObject PrototypeOrIgnore()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TitanPrototypeTools.PrefabPath);
            if (prefab == null) Assert.Ignore("Stone Golem prototype not built (licensed, git-ignored): Tools > DEADZONE > Fab > Build Titan Prototype.");
            return prefab;
        }

        [Test]
        public void Prototype_KeepsTheOriginalMeshAndRig_WithTheInfectedMaterial()
        {
            GameObject prefab = PrototypeOrIgnore();
            var skinned = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.Greater(skinned.Length, 0);
            int tris = skinned.Sum(s => Enumerable.Range(0, s.sharedMesh.subMeshCount).Sum(i => (int)s.sharedMesh.GetIndexCount(i) / 3));
            Assert.AreEqual(21892, tris, "original mesh kept (no decimation of the boss)");
            Assert.IsTrue(skinned.All(s => s.bones.All(b => b != null)), "rig intact: no missing bone references");
            int usedBones = skinned.SelectMany(s => s.bones).Distinct().Count();
            TestContext.WriteLine($"bones used by the skin: {usedBones} (vendor armature has 60)");
            Assert.Greater(usedBones, 20);
            Assert.LessOrEqual(usedBones, 60);
            Assert.IsTrue(skinned.All(s => s.sharedMaterials.All(m => m != null && m.name == "M_Titan_Infected")));
            Assert.IsNotNull(prefab.GetComponent<TitanIdleMotion>());
            StringAssert.DoesNotContain("/Resources/", TitanPrototypeTools.PrefabPath, "prototype never ships through Resources");
        }

        [Test]
        public void VendorMaterial_IsUntouched_AndTheCopyCarriesTheInfectionLook()
        {
            PrototypeOrIgnore();
            var vendor = AssetDatabase.LoadAssetAtPath<Material>(TitanPrototypeTools.SourceMaterial);
            var copy = AssetDatabase.LoadAssetAtPath<Material>(TitanPrototypeTools.MaterialPath);
            Color vendorGlow = vendor.GetColor("_Color_emisive");
            Assert.AreEqual(1f, vendorGlow.r, 1e-3f); Assert.AreEqual(0.3929f, vendorGlow.g, 1e-3f); Assert.AreEqual(0f, vendorGlow.b, 1e-3f);
            Color glow = copy.GetColor("_Color_emisive");
            Assert.Greater(glow.r, glow.g * 3f, "infection glow is red-orange, not the vendor's yellow-orange lava");
            Color armour = copy.GetColor("_Base");
            Assert.Less(armour.grayscale, vendor.GetColor("_Base").grayscale, "armour is darker than the vendor stone");
        }
    }
}
