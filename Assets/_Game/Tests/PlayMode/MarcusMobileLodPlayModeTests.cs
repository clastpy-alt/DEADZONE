using System.Collections;
using System.IO;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>DZ-006: the mobile Marcus walks with the shared humanoid controller on LOD0, and renders next to the premium model.</summary>
    public sealed class MarcusMobileLodPlayModeTests
    {
        private GameObject stage;
        private int errorLogs;

        private void CountErrors(string m, string s, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) errorLogs++;
        }

        [SetUp] public void SetUp() => Application.logMessageReceived += CountErrors;

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CountErrors;
            if (stage != null) Object.Destroy(stage);
        }

        private static GameObject Load(string path)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) Assert.Ignore(path + " not installed (licensed, git-ignored).");
            return prefab;
#else
            Assert.Ignore("Editor-only."); return null;
#endif
        }

        private static IEnumerator WalkAndShoot(GameObject prefab, string shot, System.Action<Transform, Quaternion> checkHand)
        {
            GameObject root = TitanPreviewStage.Build(prefab, out Camera camera, out GameObject model);
            var group = model.GetComponent<LODGroup>();
            if (group != null) group.ForceLOD(0);
            Animator animator = model.GetComponentInChildren<Animator>();
            Assert.IsNotNull(animator);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // offscreen preview stage: the game keeps CullUpdateTransforms
            animator.SetFloat("Speed", 1f);
            Transform hand = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            Quaternion start = hand != null ? hand.rotation : Quaternion.identity;
            yield return new WaitForSeconds(1.2f);
            checkHand?.Invoke(hand, start);

            var rt = new RenderTexture(1080, 1920, 24);
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            var frame = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            frame.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            frame.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            string folder = Path.Combine(Application.dataPath, "..", "Docs", "Screenshots", "graphics_overhaul_v20");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, shot), frame.EncodeToPNG());
            Object.Destroy(frame);
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(root);
        }

        [UnityTest]
        public IEnumerator MobileLod0_Walks_AndRendersNextToThePremiumModel()
        {
            GameObject mobile = Load("Assets/_Game/Art/Fab/Premium/Marcus_Renegade_Mobile.prefab");
            GameObject premium = Load("Assets/_Game/Art/Fab/Premium/Marcus_Renegade.prefab");
            yield return WalkAndShoot(premium, "10_marcus_premium.png", null);
            yield return WalkAndShoot(mobile, "10_marcus_mobile_lod0.png", (hand, start) =>
            {
                Assert.IsNotNull(hand, "humanoid hand bone found on the mobile model");
                Assert.Greater(Quaternion.Angle(start, hand.rotation), 1f, "walk animation drives the mobile skeleton");
            });
            Assert.AreEqual(0, errorLogs);
        }
    }
}
