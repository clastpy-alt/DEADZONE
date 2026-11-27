#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Deadzone.Heroes;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    public sealed class CommanderPackPlayModeTests
    {
        private const string PrefabFolder = "Assets/_Game/Prefabs/Commanders";
        private static readonly string[] HeroIds = { "marcus", "raven", "viktor", "nyx", "engineer", "mira" };
        private static readonly string[] MovementStates = { "Idle", "Walk", "Run", "Aim" };
        private static readonly string[] Actions = { "Attack", "Reload", "Hit", "Death" };
        private readonly List<GameObject> instances = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject instance in instances) Object.Destroy(instance);
            instances.Clear();
        }

        [UnityTest]
        public IEnumerator AllCommandersAnimateThroughEveryState()
        {
            foreach (string id in HeroIds)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{id}.prefab");
                Assert.IsNotNull(prefab, id);
                GameObject instance = Object.Instantiate(prefab);
                instances.Add(instance);
                Animator animator = instance.GetComponent<Animator>();
                Assert.IsNotNull(animator, id);
                // Headless runs have no camera, so offscreen culling would freeze the pose being asserted.
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Assert.IsTrue(animator.avatar.isValid && !animator.avatar.isHuman, id);
                Assert.IsFalse(animator.applyRootMotion, id);

                var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.IsNotNull(skin, id);
                Assert.AreEqual(18, skin.bones.Length, id);
                Assert.IsTrue(skin.sharedMaterials.All(material => material.shader.name == "Universal Render Pipeline/Lit"), id);
                var clips = animator.runtimeAnimatorController.animationClips.ToDictionary(clip => clip.name);
                Assert.AreEqual(8, clips.Count, id);
                yield return null;

                for (int i = 0; i < MovementStates.Length; i++)
                {
                    string state = MovementStates[i];
                    Quaternion[] previousPose = state == "Aim" ? ReadRotations(skin.bones) : null;
                    animator.SetInteger("Motion", i);
                    Step(animator, 0.25f);
                    Assert.IsTrue(clips[state].isLooping, $"{id}/{state}");
                    if (state == "Aim")
                    {
                        // The source clip holds a fixed aiming pose for the full loop.
                        AssertState(animator, state, id);
                        Assert.IsTrue(skin.bones.Where((bone, j) => Quaternion.Angle(previousPose[j], bone.localRotation) > 0.1f).Any(), id);
                        Quaternion[] aimPose = ReadRotations(skin.bones);
                        Step(animator, clips[state].length + 0.25f);
                        AssertState(animator, state, id);
                        AssertPoseHolds(skin.bones, aimPose, id);
                    }
                    else AssertPoseChanges(animator, skin.bones, id, state);
                }

                foreach (string state in Actions)
                {
                    animator.SetTrigger(state);
                    Step(animator, 0.13f);
                    Assert.IsFalse(clips[state].isLooping, $"{id}/{state}");
                    AssertPoseChanges(animator, skin.bones, id, state);
                    Step(animator, clips[state].length + 0.25f);
                    AssertState(animator, state == "Death" ? "Death" : "Aim", id);
                }

                Quaternion[] deathPose = ReadRotations(skin.bones);
                animator.SetInteger("Motion", 2);
                animator.SetTrigger("Attack");
                Step(animator, 0.5f);
                AssertState(animator, "Death", id);
                AssertPoseHolds(skin.bones, deathPose, id);
                Assert.AreEqual(Vector3.zero, instance.transform.position, id);
            }
        }

        [Test]
        public void AllPortraitsAndAvatarsAreRegisteredWithoutChangingStartingHeroes()
        {
            HeroDatabase database = HeroDatabase.Load();
            foreach (string id in HeroIds)
            {
                HeroDefinition hero = database.Get(id);
                Assert.IsNotNull(hero, id);
                Assert.AreEqual(id + "_portrait", hero.portrait.name, id);
                Assert.AreEqual(id + "_avatar", hero.avatar.name, id);
                Assert.AreEqual(new Vector2(512, 768), hero.portrait.rect.size, id);
                Assert.AreEqual(new Vector2(256, 256), hero.avatar.rect.size, id);
            }
            CollectionAssert.AreEquivalent(new[] { "marcus", "raven", "viktor" },
                database.definitions.Where(hero => hero.startsOwned).Select(hero => hero.heroId));
        }

        private static void AssertPoseChanges(Animator animator, Transform[] bones, string id, string state)
        {
            AssertState(animator, state, id);
            animator.Play("Base Layer." + state, 0, 0f);
            animator.Update(0f);
            Quaternion[] rotations = ReadRotations(bones);
            Vector3[] positions = bones.Select(bone => bone.localPosition).ToArray();
            animator.Play("Base Layer." + state, 0, 0.55f);
            animator.Update(0f);
            Assert.IsTrue(bones.Where((bone, i) => Quaternion.Angle(rotations[i], bone.localRotation) > 0.1f
                || (positions[i] - bone.localPosition).sqrMagnitude > 0.000001f).Any(), $"{id}/{state}: pose did not animate");
        }

        private static void AssertState(Animator animator, string state, string id) =>
            Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer." + state), $"{id}: expected {state}");

        private static Quaternion[] ReadRotations(Transform[] bones) => bones.Select(bone => bone.localRotation).ToArray();

        private static void AssertPoseHolds(Transform[] bones, Quaternion[] pose, string id) =>
            Assert.IsTrue(bones.Select((bone, i) => Quaternion.Angle(pose[i], bone.localRotation)).All(angle => angle < 0.1f), id);

        private static void Step(Animator animator, float seconds)
        {
            const float frame = 0.01f;
            for (float elapsed = 0f; elapsed < seconds; elapsed += frame) animator.Update(frame);
        }
    }
}
#endif
