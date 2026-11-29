using System.Collections;
using System.IO;
using Deadzone.Visuals;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Deadzone.Tests.PlayMode
{
    /// <summary>GFX-006: the Stone Golem TITAN prototype in its own preview stage — idles, stays grounded, renders a frame.</summary>
    public sealed class TitanPreviewPlayModeTests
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

        private static GameObject LoadPrototypeOrIgnore()
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Fab/StoneGolem/Titan/Titan_StoneGolem_Infected.prefab");
            if (prefab == null) Assert.Ignore("Stone Golem prototype (licensed, git-ignored) not built.");
            return prefab;
#else
            Assert.Ignore("Editor-only preview.");
            return null;
#endif
        }

        [UnityTest]
        public IEnumerator Prototype_Idles_StaysGrounded_AndRendersAFrame()
        {
            GameObject prefab = LoadPrototypeOrIgnore();
            stage = TitanPreviewStage.Build(prefab, out Camera camera, out GameObject model);
            var idle = model.GetComponent<TitanIdleMotion>();
            Assert.IsNotNull(idle);
            Assert.GreaterOrEqual(idle.BoundBones, 7, "spine, neck, head, shoulders and arms found on the rig");

            Transform head = null;
            foreach (Transform t in model.GetComponentsInChildren<Transform>()) if (t.name == "head.x") head = t;
            Assert.IsNotNull(head);
            Quaternion first = head.localRotation;
            yield return new WaitForSeconds(0.9f);
            Assert.Greater(Quaternion.Angle(first, head.localRotation), 0.05f, "the head sways (procedural idle running)");

            Bounds b = TitanPreviewStage.BoundsOf(model);
            Assert.AreEqual(stage.transform.position.y, b.min.y, 0.15f, "feet on the stage floor, not floating or sunk");
            Assert.That(b.size.y, Is.InRange(2f, 6f), "about 3.2 m tall as authored");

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
            File.WriteAllBytes(Path.Combine(folder, "09_stone_golem_titan.png"), frame.EncodeToPNG());
            Object.Destroy(frame);
            rt.Release();
            Object.Destroy(rt);
            Assert.AreEqual(0, errorLogs);
        }
    }
}
